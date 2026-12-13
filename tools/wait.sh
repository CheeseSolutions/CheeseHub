#!/usr/bin/env bash
# Waits for GitHub CI without hanging: PR checks, a workflow run by id, the run a workflow starts for a commit, or a
# workflow it starts itself (dispatch: the run is the first one with a higher id than any before the start, so no clock
# or time zone is compared).
# Every gh call may fail (HTTP 502, rate limits): failures are retried, never mistaken for a result. A PR without any
# checks (repos without PR CI) counts as done once the grace period has passed with none reported. A failed or
# cancelled check (or job) decides its PR (or run) at once, without waiting for the rest (--all waits for every check).
# A PR whose head commit moves (a new push) is followed to the new commit, said so, and gets a fresh grace period.
# A commit the workflow never runs for (a push whose files its paths filter skips) is reported once the grace period
# has passed, instead of waiting for the timeout: wait on the run of the last commit it covers.
# Prints one line per finished item and a summary; exits 0 when everything passed, 1 when something failed or was
# cancelled, 2 on a usage error, 3 on timeout, 4 when a workflow has no run for the commit.
#
# Usage:
#   tools/wait.sh pr <owner/repo#n>...            e.g. tools/wait.sh pr CheeseSolutions/CheeseGit#64 CheeseSolutions/packages#8
#   tools/wait.sh run <owner/repo> <run-id>...
#   tools/wait.sh workflow <owner/repo> <workflow file> <commit sha or tag>   (a short sha works: it is resolved first;
#                 a tag not created yet, e.g. right after merging a release PR, is waited for up to 15 min)
#   tools/wait.sh dispatch <owner/repo> <workflow file> [--ref <branch>] [-f key=value]...   starts it, then waits
# Options (before the mode): --timeout <minutes> (default 120), --grace <seconds> (default 120: how long a PR may show
# no checks before it counts as having none), --interval <seconds> (default 30), --all (wait for every check even
# after one failed).
# Owner defaults to CheeseSolutions when a repo is given without one. Run it in the background and wait for it to exit.
set -uo pipefail

timeout_min=120 grace=120 interval=30 all=false
while [ $# -gt 0 ]; do
    case "$1" in
        --all) all=true; shift ;;
        --timeout) timeout_min=$2; shift 2 ;;
        --grace) grace=$2; shift 2 ;;
        --interval) interval=$2; shift 2 ;;
        *) break ;;
    esac
done
[ $# -ge 2 ] || { sed -n '2,19p' "$0" >&2; exit 2; }
mode=$1; shift
start=$(date +%s)
deadline=$((start + timeout_min * 60))
failed=0

repo_of() { case "$1" in */*) echo "$1" ;; *) echo "CheeseSolutions/$1" ;; esac; }
log() { echo "[$(date +%H:%M:%S)] $*"; }
timed_out() { [ "$(date +%s)" -ge "$deadline" ]; }

# One PR: echoes "pending", "none", or "done <pass|fail> <summary>".
pr_state() {
    local repo=$1 n=$2 out err
    err=$(mktemp)
    out=$(gh pr checks "$n" -R "$repo" --json name,bucket 2>"$err")
    local code=$?
    if [ $code -ne 0 ] && [ $code -ne 8 ]; then
        # gh exits 1 with this message when the head commit has no checks at all.
        if grep -q "no checks reported" "$err"; then rm -f "$err"; echo none; return; fi
        rm -f "$err"; echo pending; return   # an API failure: ask again
    fi
    rm -f "$err"
    [ -n "$out" ] && [ "$out" != "[]" ] || { echo none; return; }
    local summary bad pending
    summary=$(echo "$out" | jq -r '[.[].bucket] | group_by(.) | map("\(.[0])=\(length)") | join(" ")')
    bad=$(echo "$out" | jq -r '[.[] | select(.bucket == "fail" or .bucket == "cancel") | .name] | join(", ")')
    pending=$(echo "$out" | jq -r '[.[] | select(.bucket == "pending") | .name] | join(", ")')
    if [ -n "$bad" ] && { [ -z "$pending" ] || ! $all; }; then
        echo "done fail $summary; failed: $bad${pending:+; still running: $pending}"; return
    fi
    if [ -n "$pending" ]; then echo pending; return; fi
    echo "done pass $summary"
}

wait_prs() {
    local -A left=() head=() since=()
    local item
    for item in "$@"; do
        [[ "$item" == *"#"* ]] || { echo "not owner/repo#n: $item" >&2; exit 2; }
        item="$(repo_of "${item%%#*}")#${item##*#}"
        left["$item"]=1 since["$item"]=$start
    done
    while [ ${#left[@]} -gt 0 ]; do
        for item in "${!left[@]}"; do
            local repo=${item%%#*} n=${item##*#} state sha
            # The head commit: a push while waiting starts new checks, which are what counts now.
            if sha=$(gh pr view "$n" -R "$repo" --json headRefOid -q .headRefOid 2>/dev/null) && [ -n "$sha" ]; then
                if [ -z "${head[$item]:-}" ]; then
                    head["$item"]=$sha
                elif [ "${head[$item]}" != "$sha" ]; then
                    log "$item: head moved ${head[$item]:0:7} -> ${sha:0:7}; following the new commit"
                    head["$item"]=$sha since["$item"]=$(date +%s)
                fi
            fi
            state=$(pr_state "$repo" "$n")
            local at="${head[$item]:0:7}"
            case "$state" in
                none)
                    if [ $(( $(date +%s) - ${since[$item]} )) -ge "$grace" ]; then
                        log "$item@$at: no checks (none reported after ${grace}s) — ok"; unset "left[$item]"
                    fi ;;
                done\ pass*) log "$item@$at: passed (${state#done pass })"; unset "left[$item]" ;;
                done\ fail*) log "$item@$at: FAILED (${state#done fail })"; failed=1; unset "left[$item]" ;;
            esac
        done
        [ ${#left[@]} -gt 0 ] || break
        timed_out && { log "timeout after ${timeout_min} min; still waiting on: ${!left[*]}"; exit 3; }
        sleep "$interval"
    done
}

# One run: waits until completed; sets failed on anything but success/skipped/neutral.
wait_run() {
    local repo=$1 id=$2 s bad
    while :; do
        # A failed job decides the run; the rest need not finish (unless --all).
        if ! $all && bad=$(gh run view "$id" -R "$repo" --json jobs -q '[.jobs[] | select(.conclusion == "failure" or .conclusion == "cancelled" or .conclusion == "timed_out") | "\(.name): \(.conclusion)"] | join(", ")' 2>/dev/null) && [ -n "$bad" ]; then
            log "$repo run $id: FAILED ($bad; other jobs may still run)"
            failed=1
            return
        fi
        if s=$(gh run view "$id" -R "$repo" --json status,conclusion -q '"\(.status) \(.conclusion)"' 2>/dev/null) &&
           [ "${s%% *}" = completed ]; then
            local conclusion=${s#* }
            case "$conclusion" in
                success|skipped|neutral) log "$repo run $id: $conclusion" ;;
                *) log "$repo run $id: FAILED ($conclusion)"
                   gh run view "$id" -R "$repo" --json jobs -q '.jobs[] | select(.conclusion != "success" and .conclusion != "skipped") | "   \(.name): \(.conclusion)"' 2>/dev/null
                   failed=1 ;;
            esac
            return
        fi
        timed_out && { log "timeout after ${timeout_min} min waiting on $repo run $id"; exit 3; }
        sleep "$interval"
    done
}

case "$mode" in
    pr) wait_prs "$@" ;;
    run)
        repo=$(repo_of "$1"); shift
        for id in "$@"; do
            # An empty id (a lookup that found nothing) must not pass as a result.
            [[ "$id" =~ ^[0-9]+$ ]] || { echo "not a run id: '$id' (to find a commit's run, use: workflow <repo> <file> <sha>)" >&2; exit 2; }
            wait_run "$repo" "$id"
        done ;;
    dispatch)
        [ $# -ge 2 ] || { echo "dispatch needs <owner/repo> <workflow file> [--ref <branch>] [-f key=value]..." >&2; exit 2; }
        repo=$(repo_of "$1") wf=$2; shift 2
        # The newest dispatched run before the start; ids only grow, so the new run is the first with a higher one.
        until before=$(gh run list -R "$repo" --workflow "$wf" --event workflow_dispatch -L 1 --json databaseId -q '.[0].databaseId // 0' 2>/dev/null); do
            timed_out && { log "timeout: cannot list $wf runs on $repo"; exit 3; }
            sleep 5
        done
        gh workflow run "$wf" -R "$repo" "$@" >/dev/null || { echo "could not start $wf on $repo" >&2; exit 2; }
        log "started $wf on $repo; waiting for its run (newest before: ${before})"
        while :; do
            id=$(gh run list -R "$repo" --workflow "$wf" --event workflow_dispatch -L 5 --json databaseId -q "[.[] | select(.databaseId > $before) | .databaseId] | min // empty" 2>/dev/null)
            [ -n "$id" ] && break
            timed_out && { log "timeout: no run of $wf appeared"; exit 3; }
            sleep 5
        done
        log "$repo $wf run $id"
        wait_run "$repo" "$id" ;;
    workflow)
        [ $# -eq 3 ] || { echo "workflow needs <owner/repo> <workflow file> <commit sha or tag>" >&2; exit 2; }
        repo=$(repo_of "$1") wf=$2 ref=$3
        # A tag may not exist yet (merging a release PR creates it during the run): wait for it, up to tag_wait.
        # A sha GitHub does not know is a usage error; any other failure is retried.
        tag_wait=900 waited_tag=false errf=$(mktemp); trap 'rm -f "$errf"' EXIT; trap 'exit 143' TERM INT
        until sha=$(gh api "repos/$repo/commits/$ref" -q .sha 2>"$errf"); do
            err=$(cat "$errf")
            if [[ "$err" == *"HTTP 404"* || "$err" == *"HTTP 422"* ]]; then
                [[ "$ref" =~ ^[0-9a-f]{7,40}$ ]] && { echo "unknown commit $ref in $repo" >&2; exit 2; }
                $waited_tag || { log "tag $ref not in $repo yet; waiting up to $((tag_wait / 60)) min for it"; waited_tag=true; }
                if [ $(( $(date +%s) - start )) -ge "$tag_wait" ]; then
                    echo "no tag $ref in $repo after $((tag_wait / 60)) min" >&2; exit 2
                fi
            fi
            timed_out && { log "timeout: cannot resolve $ref in $repo"; exit 3; }
            sleep 10
        done
        # The run started before the tag existed; the grace period for it counts from now.
        start=$(date +%s)
        log "waiting for $wf on $repo@${sha:0:7}"
        while :; do
            id=$(gh run list -R "$repo" --workflow "$wf" --commit "$sha" -L 1 --json databaseId -q '.[0].databaseId // empty' 2>/dev/null)
            [ -n "$id" ] && break
            if [ $(( $(date +%s) - start )) -ge "$grace" ]; then
                log "no $wf run for ${sha:0:7} after ${grace}s: its trigger skips this commit (paths filter?); wait on the run of the last commit it covers"
                exit 4
            fi
            timed_out && { log "timeout: $wf never started for ${sha:0:7}"; exit 3; }
            sleep "$interval"
        done
        log "$repo $wf run $id"
        wait_run "$repo" "$id" ;;
    *) echo "unknown mode $mode (pr, run, workflow, dispatch)" >&2; exit 2 ;;
esac

[ $failed -eq 0 ] && log "all passed" || log "something FAILED"
exit $failed
