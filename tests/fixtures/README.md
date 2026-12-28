# Presentation contract fixtures

These fixtures exercise the proposed v1 vocabulary in `docs/PRESENTATION-CONTRACT.md`. All are UTF-8 without BOM. Stage 1 valid acceptance checks use the `stage1-*.json` files and other applicable implicit-layout fixtures. Stage 2 adds explicit layout and diagrams. These files are not proof of importer support yet; use the Core tests to assert their expected outcomes. The formal schema will be finalized after the vertical slice.

| File | Expected outcome |
| --- | --- |
| `valid/stage1-minimal.json` | Stage 1: accept two slides with implicit layout and static/code-emphasis steps. |
| `valid/stage1-unrelated.json` | Stage 1: accept an unrelated arithmetic topic using implicit layout. |
| `valid/minimal-enumeration.json` | Stage 2: accept two slides; implicit and explicit layout/state, CRLF normalized, terminal empty line preserved, code annotation and visible/emphasis state. |
| `valid/unrelated-conversion.json` | Accept unrelated subject, plain-text syntax mode, implicit default layout and step. |
| `valid/version-decimal.json`, `valid/version-exponent.json` | Accept mathematically integral version 1, independent of token spelling. |
| `valid/title-200-codepoints.json` | Accept exactly 200 astral Unicode scalars (400 UTF-16 code units). |
| `invalid/version-rounded-fraction.json` | Reject the exact nonintegral version even if converted to a rounded number. |
| `invalid/version-huge-exponent.json` | Reject oversized numeric value safely; no unhandled exception or allocation based on the exponent. |
| `invalid/unsupported-version.json` | Reject unsupported version. |
| `invalid/duplicate-property.json` | Reject duplicate object member before schema/typed validation. |
| `invalid/property-case.json` | Reject incorrect property casing. |
| `invalid/unpaired-surrogate.json` | Reject unpaired escaped surrogate as invalid Unicode. |
| `invalid/title-201-codepoints.json` | Reject title over the 200-code-point limit. |
| `invalid/unknown-property.json`, `invalid/unknown-kind.json` | Reject unsupported property or element kind; no external resolution. |
| `invalid/null-required.json` | Reject null title. |
| `invalid/malformed-json.json` | Reject malformed JSON before semantic validation. |
| `invalid/missing-layout-ref.json`, `invalid/duplicate-layout-ref.json` | Stage 2: reject unknown/missing or duplicate layout element reference. |
| `invalid/duplicate-element-id.json` | Reject duplicate slide-local IDs. |
| `invalid/unknown-visible-element.json` | Reject missing visible element reference. |
| `invalid/code-line-out-of-range.json`, `invalid/hidden-emphasis.json` | Reject out-of-range code emphasis and emphasis on hidden elements. |
| `invalid/layout-depth-4.json` | Stage 2: reject four nested group levels; provisional maximum is three. |
| `invalid/source-line-limit.json` | Reject a logical code line of 1,001 scalars. |

For input-budget tests, construct an oversized stream or clipboard string in the test harness rather than committing megabytes of repetitive data. Add diagram, animation and full lesson fixtures when their integrated vertical slices are verified. Negative fixtures intentionally contain malformed content; do not use a generic formatter to repair them.
