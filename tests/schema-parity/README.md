# Independent schema parity tests

This is optional developer tooling, not part of Intuvis, its runtime, published executable, or its .NET dependencies. The desktop importer uses strict `System.Text.Json` and the Core structural/semantic validator. An independent, standards-based evaluator tests the frozen standalone v1 schema for structural agreement. It does not replace semantic checks or execute any instructional content.

## Reproduce on Windows

Use Python 3.12 (verified with 3.12.10), from the repository root. Install into a disposable virtual environment outside the checkout, not globally:

```powershell
$venv = Join-Path $env:TEMP 'intuvis-schema-parity'
python -m venv $venv
& "$venv\Scripts\python.exe" -m pip install -r tests/schema-parity/requirements.txt
& "$venv\Scripts\python.exe" -m pip check
& "$venv\Scripts\python.exe" tests/schema-parity/run_parity.py
dotnet test tests/Intuvis.Core.Tests/Intuvis.Core.Tests.csproj
```

The package installation needs access to a package source (or already available wheels). Evaluation after installation requires no network. The pinned `jsonschema` 4.26.0 uses Draft 2020-12 and the trusted local schema; all listed dependencies are MIT except typing-extensions (PSF-2.0). A source version review and dependency audit should accompany future updates.

## Expected outcomes

- **Valid:** parse and pass structure; Core must also accept.
- **Preparse-invalid:** bytes/UTF-8, duplicate names, malformed JSON, unpaired surrogate or depth/budget violation reject before schema evaluation. Schema operates on parsed values and cannot enforce all raw-input rules.
- **Structural-invalid:** reject under schema rules, including unknown fields, unrecognized kinds and invalid bounded numbers. Extremely large nonzero number tokens cannot fit any v1 integer field; the harness rejects them without constructing an enormous integer.
- **Semantic-invalid:** pass structural schema validation deliberately; Core must reject cross-references, scope uniqueness, full node rectangles, layout/group depth, line ranges and resource totals. Do not weaken either test to make these appear equivalent.

Every checked-in fixture is explicitly classified by the runner, which fails on an unclassified or missing file. It also validates both samples, extracts and checks all four complete JSON presentation examples from the contract and guide, and checks generated raw-byte, exact-number and Unicode boundary cases. Layout and diagnostic fragments in the documentation are not complete presentations. Core's independent tests and application loader supply the semantic/behavioral oracle.

The evaluator parses JSON decimals using `Decimal` plus an exact integer type check. It never rounds a number token through binary floating point. A zero mantissa is exactly zero even when its exponent magnitude exceeds Decimal's representable exponent range. UTF-8, Unicode scalar validity, duplicate names and parsing limits are checked independently of JSON Schema. Local references are audited, and a private registry rejects all retrieval; the synthetic external-reference test must fail closed.

Source: [Draft 2020-12](https://json-schema.org/draft/2020-12), [jsonschema](https://pypi.org/project/jsonschema/4.26.0/), [referencing registry](https://referencing.readthedocs.io/en/stable/intro/).
