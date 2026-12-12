#!/usr/bin/env bash
# Waits for GitHub CI without hanging: PR checks, a workflow run by id, or the run a workflow starts for a commit.
# Every gh call may fail (HTTP 502, rate limits): failures are retried, never mistaken for a result. A PR without any
# checks (repos without PR CI) counts as done once the grace period has passed with none reported. Prints one line per
# finished item and a summary; exits 0 when everything passed, 1 when something failed or was cancelled, 2 on a usage
# error, 3 on timeout.
#
# Usage:
#   tools/wait.sh pr <owner/repo#n>...            e.g. tools/wait.sh pr CheeseSolutions/CheeseGit#64 CheeseSolutions/packages#8
#   tools/wait.sh run <owner/repo> <run-id>...
#   tools/wait.sh workflow <owner/repo> <workflow file> <commit sha or tag>
# Options (before the mode): --timeout <minutes> (default 120), --grace <seconds> (default 120: how long a PR may show
# no checks before it counts as having none), --interval <seconds> (default 30).
# Owner defaults to CheeseSolutions when a repo is given without one. Run it in the background and wait for it to exit.
set -uo pipefail

timeout_min=120 grace=120 interval=30
while [ $# -gt 0 ]; do
    case "$1" in
        --timeout) timeout_min=$2; shift 2 ;;
        --grace) grace=$2; shift 2 ;;
        --interval) interval=$2; shift 2 ;;
        *) break ;;
    esac
done
[ $# -ge 2 ] || { sed -n '2,15p' "$0" >&2; exit 2; }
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
    if echo "$out" | jq -e 'any(.[]; .bucket == "pending")' > /dev/null; then echo pending; return; fi
    local summary bad
    summary=$(echo "$out" | jq -r '[.[].bucket] | group_by(.) | map("\(.[0])=\(length)") | join(" ")')
    bad=$(echo "$out" | jq -r '[.[] | select(.bucket == "fail" or .bucket == "cancel") | .name] | join(", ")')
    if [ -n "$bad" ]; then echo "done fail $summary; failed: $bad"; else echo "done pass $summary"; fi
}

wait_prs() {
    local -A left=()
    local item
    for item in "$@"; do
        [[ "$item" == *"#"* ]] || { echo "not owner/repo#n: $item" >&2; exit 2; }
        left["$(repo_of "${item%%#*}")#${item##*#}"]=1
    done
    while [ ${#left[@]} -gt 0 ]; do
        for item in "${!left[@]}"; do
            local repo=${item%%#*} n=${item##*#} state
            state=$(pr_state "$repo" "$n")
            case "$state" in
                none)
                    if [ $(( $(date +%s) - start )) -ge "$grace" ]; then
                        log "$item: no checks (none reported after ${grace}s) — ok"; unset "left[$item]"
                    fi ;;
                done\ pass*) log "$item: passed (${state#done pass })"; unset "left[$item]" ;;
                done\ fail*) log "$item: FAILED (${state#done fail })"; failed=1; unset "left[$item]" ;;
            esac
        done
        [ ${#left[@]} -gt 0 ] || break
        timed_out && { log "timeout after ${timeout_min} min; still waiting on: ${!left[*]}"; exit 3; }
        sleep "$interval"
    done
}

# One run: waits until completed; sets failed on anything but success/skipped/neutral.
wait_run() {
    local repo=$1 id=$2 s
    while :; do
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
        for id in "$@"; do wait_run "$repo" "$id"; done ;;
    workflow)
        [ $# -eq 3 ] || { echo "workflow needs <owner/repo> <workflow file> <commit sha or tag>" >&2; exit 2; }
        repo=$(repo_of "$1") wf=$2 ref=$3
        sha=$(gh api "repos/$repo/commits/$ref" -q .sha 2>/dev/null) || { echo "unknown commit or tag $ref in $repo" >&2; exit 2; }
        log "waiting for $wf on $repo@${sha:0:7}"
        while :; do
            id=$(gh run list -R "$repo" --workflow "$wf" --commit "$sha" -L 1 --json databaseId -q '.[0].databaseId // empty' 2>/dev/null)
            [ -n "$id" ] && break
            timed_out && { log "timeout: $wf never started for ${sha:0:7}"; exit 3; }
            sleep "$interval"
        done
        log "$repo $wf run $id"
        wait_run "$repo" "$id" ;;
    *) echo "unknown mode $mode (pr, run, workflow)" >&2; exit 2 ;;
esac

[ $failed -eq 0 ] && log "all passed" || log "something FAILED"
exit $failed
