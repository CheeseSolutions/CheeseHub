# CheeseBoard: where the built-in SPICE models come from

Checked 2026-12-19 (`src/CheeseBoard.Formats/SpiceModels.cs` at `cfac242`). The values came in with one commit (CheeseBoard#12),
written by an AI session without a source. They were compared, value by value, with 95,291 published `.model` lines (the
KiCad-Spice-Library collection, OrCAD's `jpwrbjt.lib`), MicroSim's 1991 `EVAL.LIB` and datasheets. "Distinctive" leaves out
defaults such as `XTI=3`.

| Model | Distinctive values that match | Published where | Terms found |
|---|---|---|---|
| 2N3904, 2N3906 | all (18/18, 17/17) | National models in MicroSim `EVAL.LIB` 1991; 2N3904 also in Fairchild's 2001 datasheet | "You are welcome to make as many copies of it as you find convenient" |
| 2N5088 | all (18/18) | Fairchild's datasheet; collections on the LTspice wiki | none |
| 1N4001 | all (9/9) | same | none |
| LED red, green | all (8/8 each) | same ("LedRed", "LedGreen") | none |
| LED blue | 7/8 (own N) | same | none |
| 1N4148 | 6/8; BV, IBV added | LTspice `standard.dio` | "Linear Technology Corporation. All rights reserved" |
| 1N5817 | 5/8; VJ, BV, IBV added | LTspice `standard.dio` | same |
| 2N5457 | 4/6; capacitances differ | LTspice wiki, labelled National elsewhere | none |
| MPF102 | 4/6, but of the **2N3819** | `EVAL.LIB` 1991, LTspice `standard.jft` | as above |
| 1N34A | 2/6 | LTspice wiki | none |
| J201 | 2/7 | mixture | - |
| BC547B, BC549C, BC557B | 4/20 at most | mixtures of Philips models, rounded | - |
| J175 | none | - | - |
| 2N7000, BS170, BS250 | none; round numbers | - | - |
| 12AX7, 12AU7, 12AT7 | all | Norman Koren, Glass Audio 1996, and its errata | published article; no licence stated |
| 6V6 | all | the "Koren_Tubes" collection | none |
| EL84 | none (published: 21.29, 1.24, 401.7, 4500, 111.04, 17.9) | - | - |

The bridge rectifier's diode is the 1N4001, rounded. The 555, LM386, op-amp and regulator subcircuits explain their own design.

Analog Devices' licence page for SPICE models says of the third-party models in its library: "These models may not be
redistributed" (read through a search engine; the page itself did not load). Nothing found settles whether bare parameter
values are protected at all.

## Wrong values
- **BC547B, BC557B:** `IS` is a tenth of the published one (2.39f for 23.9f, 3.83f for 38.3f). Calculated base-emitter voltage
  at 2 mA, 5 V: BC547B 710 mV (datasheet 580 to 700, typically 660; published model 655), BC557B 695 mV (published model 640).
  BC547B gain at 0.1 mA: 177 (published model 302).
- **MPF102** is a 2N3819. **EL84** matches no published set, and drew 2.4 mA of screen current at 250 V, -7.3 V where
  Philips' datasheet says 5.5 mA.

## Used by
Samples: 2N3904 (amplifier, tremolo, vibrato), J201 (tremolo, vibrato), 2N5088, 2N5457, 1N4148, 1N5817 (tremolo), LEDs
(starter, tremolo), 12AX7 (tube amplifier). Built-in snippets: 2N3904.

## Recommendation
Own values for every transistor, JFET, MOSFET, diode and LED, fitted to datasheet figures, with the datasheet named beside each
model and tests that check those figures. Koren's tubes stay, credited in `THIRD-PARTY-NOTICES.md`; EL84 is fitted anew.

## Outcome
Chosen by the user on 2026-12-19 and done in CheeseBoard#65, the 6V6 included (its source had no terms either). Against the same
95,291 models the new values share nothing but round numbers and voltage ratings. Each part's datasheet, and where a model falls
short, is in the app's `docs/models.md`. Delete this file once the PR is merged.
