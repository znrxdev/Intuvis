"""Test-only Draft 2020-12 structural parity; never used by the desktop app."""
from decimal import Decimal, InvalidOperation
import json
from pathlib import Path
import re

from jsonschema import Draft202012Validator, validators
from referencing import Registry
from referencing.exceptions import NoSuchResource

REPO = Path(__file__).resolve().parents[2]
SCHEMA = REPO / "schemas" / "presentation.v1.schema.json"
FIXTURES = REPO / "tests" / "fixtures"
MAX_BYTES = 2 * 1024 * 1024
MAX_DEPTH = 32
SCHEMA_ID = "https://raw.githubusercontent.com/znrxdev/Intuvis/main/schemas/presentation.v1.schema.json"
DIALECT = "https://json-schema.org/draft/2020-12/schema"

class OutsideNumericContract(ValueError):
    """A valid numeric token cannot fit any bounded integer field in v1."""

def exact_float(token):
    mantissa, _, exponent = token.lower().partition("e")
    # Decimal has an exponent representation limit. All spellings of zero
    # are exactly zero; do not attempt to represent their enormous exponents.
    if not any(ch in "123456789" for ch in mantissa):
        return Decimal(0)
    if exponent:
        magnitude = exponent.lstrip("+-").lstrip("0") or "0"
        # Beyond this bound, a nonzero number is either too large for every
        # integer field in v1 or is nonintegral, regardless of other digits.
        limit = len(token) + 16
        if len(magnitude) > len(str(limit)) or int(magnitude) > limit:
            raise OutsideNumericContract("Exponent cannot fit v1 integer fields")
    return Decimal(token)

def exact_int(token):
    # Every numeric v1 field is bounded. More than ten digits cannot fit.
    if len(token.lstrip("-")) > 10:
        raise OutsideNumericContract("Integer cannot fit v1 integer fields")
    return int(token)

def no_duplicate(pairs):
    out = {}
    for key, value in pairs:
        if key in out:
            raise ValueError("Duplicate object member")
        out[key] = value
    return out

def bad_constant(_):
    raise ValueError("Non-JSON numeric constant")

def check_unicode_and_depth(value, container_depth=0):
    if isinstance(value, str):
        value.encode("utf-8", errors="strict")
    elif isinstance(value, (dict, list)):
        if container_depth >= MAX_DEPTH:
            raise ValueError("JSON container nesting limit")
        if isinstance(value, dict):
            for key, item in value.items():
                key.encode("utf-8", errors="strict")
                check_unicode_and_depth(item, container_depth + 1)
        else:
            for item in value:
                check_unicode_and_depth(item, container_depth + 1)

def parse_exact(data):
    if len(data) > MAX_BYTES:
        raise ValueError("Input byte limit, including optional BOM")
    document = json.loads(
        data.decode("utf-8-sig", errors="strict"),
        object_pairs_hook=no_duplicate,
        parse_int=exact_int,
        parse_float=exact_float,
        parse_constant=bad_constant,
    )
    check_unicode_and_depth(document)
    return document

def integer(checker, instance):
    if isinstance(instance, Decimal):
        return instance.is_finite() and instance == instance.to_integral_value()
    return Draft202012Validator.TYPE_CHECKER.is_type(instance, "integer")

ExactValidator = validators.extend(
    Draft202012Validator,
    type_checker=Draft202012Validator.TYPE_CHECKER.redefine("integer", integer),
)

def audit_local_schema(value, *, root=True):
    # Only this trusted schema is loaded; content-supplied schema URIs are
    # never resolved. Audit local references before even the meta-schema check.
    if isinstance(value, dict):
        for key, item in value.items():
            if key == "$ref" and not (isinstance(item, str) and item.startswith("#/$defs/")):
                raise ValueError("Schema contains a non-local reference")
            if key in ("$dynamicRef", "$dynamicAnchor"):
                raise ValueError("Dynamic references are not part of this contract")
            if key in ("$id", "$schema") and not root:
                raise ValueError("Unexpected nested schema resource")
            audit_local_schema(item, root=False)
    elif isinstance(value, list):
        for item in value:
            audit_local_schema(item, root=False)

def classify(data, validator):
    try:
        instance = parse_exact(data)
    except OutsideNumericContract:
        # A syntactically valid, enormous numeric value is outside every
        # bounded integer field. Avoid allocating an enormous representation.
        return "structural-invalid"
    except (ValueError, UnicodeError, InvalidOperation, RecursionError):
        return "preparse-invalid"
    return "schema-valid" if validator.is_valid(instance) else "structural-invalid"

def documentation_examples():
    expected = {"PRESENTATION-CONTRACT.md": 1, "AUTHORING-GUIDE.md": 3}
    for name, expected_count in expected.items():
        text = (REPO / "docs" / name).read_text(encoding="utf-8")
        count = 0
        # Parse all JSON fences, but validate only complete presentations;
        # the layout and import-diagnostic fragments are intentionally partial.
        for body in re.findall(r"(?m)^" + "\x60" * 3 + r"json[ \t]*\r?\n(.*?)^" + "\x60" * 3 + r"[ \t]*$", text, re.S):
            data = body.encode("utf-8")
            obj = parse_exact(data)
            if isinstance(obj, dict) and ("schemaVersion" in obj or "slides" in obj):
                if not ("schemaVersion" in obj and "slides" in obj):
                    raise ValueError(f"Incomplete presentation example in {name}")
                count += 1
                yield f"{name}:presentation-{count}", data
        if count != expected_count:
            raise ValueError(f"Expected {expected_count} complete examples in {name}, found {count}")

VALID = {
    "minimal-enumeration.json", "stage1-minimal.json", "stage1-unrelated.json",
    "unrelated-conversion.json", "title-200-codepoints.json", "version-decimal.json",
    "version-exponent.json",
}
STRUCTURAL = {
    "version-rounded-fraction.json", "version-huge-exponent.json", "unsupported-version.json",
    "property-case.json", "title-201-codepoints.json", "unknown-property.json", "unknown-kind.json",
    "null-required.json",
}
PREPARSE = {"duplicate-property.json", "malformed-json.json", "unpaired-surrogate.json"}
SEMANTIC = {
    "missing-layout-ref.json", "duplicate-layout-ref.json", "duplicate-element-id.json",
    "unknown-visible-element.json", "code-line-out-of-range.json", "hidden-emphasis.json",
    "layout-depth-4.json", "source-line-limit.json",
}

def fixture_cases():
    valid_paths = {p.name for p in (FIXTURES / "valid").glob("*.json")}
    invalid_paths = {p.name for p in (FIXTURES / "invalid").glob("*.json")}
    if valid_paths != VALID or invalid_paths != STRUCTURAL | PREPARSE | SEMANTIC:
        raise ValueError("Unclassified or missing fixture: update the explicit case sets")
    for folder, names, purpose, expected in [
        ("valid", VALID, "valid", "schema-valid"),
        ("invalid", STRUCTURAL, "structural", "structural-invalid"),
        ("invalid", PREPARSE, "preparse", "preparse-invalid"),
        ("invalid", SEMANTIC, "semantic", "schema-valid"),
    ]:
        for name in sorted(names):
            yield f"{purpose}:{name}", (FIXTURES / folder / name).read_bytes(), expected
    sample_paths = sorted((REPO / "samples").glob("*.json"))
    if {p.name for p in sample_paths} != {"enumerators.json", "water-cycle.json"}:
        raise ValueError("Expected the two reference sample presentations")
    for path in sample_paths:
        yield f"sample:{path.name}", path.read_bytes(), "schema-valid"
    for name, data in documentation_examples():
        yield f"doc:{name}", data, "schema-valid"

def generated_cases():
    base = '{"schemaVersion":%s,"title":"A","slides":[{"id":"slide","title":"S","elements":[{"id":"body","kind":"text","role":"body","text":"X"}]}]}'
    for version, expected in [("10e-1", "schema-valid"), ("true", "structural-invalid"),
                              ("0.9999999999999999999999999999999999999999", "structural-invalid"),
                              ("1e-1000", "structural-invalid"),
                              ("1e9999999999999999999999999", "structural-invalid")]:
        yield f"generated:version-{version}", (base % version).encode(), expected
    graph = '''{"schemaVersion":1,"title":"T","slides":[{"id":"s","title":"S","elements":[{"id":"d","kind":"diagram","viewport":{"width":10,"height":10},"nodes":[{"id":"n","text":"N","bounds":{"x":%s,"y":0,"width":1,"height":1}}],"edges":[]}]}]}'''
    for x, expected in [("0e99999999999999999999999999999999", "schema-valid"),
                         ("0.000e-99999999999999999999999999999999", "schema-valid"),
                         ("9.0", "schema-valid"), ("9.000000000000000000001", "structural-invalid"),
                         ("4097", "structural-invalid"),
                         ("10", "schema-valid")]: # structurally bounded; Core checks full rectangle
        yield f"generated:node-x-{x}", (graph % x).encode(), expected
    for title, expected in [("\u00a0", "structural-invalid"), ("\u001c", "schema-valid"), ("\ufeff", "schema-valid")]:
        data = (base % "1").replace('"title":"A"', '"title":' + json.dumps(title)).encode()
        yield f"generated:title-U+{ord(title):04X}", data, expected
    original = (base % "1").encode()
    yield "generated:invalid-utf8", original.replace(b'"A"', b'"\xff"'), "preparse-invalid"
    yield "generated:BOM-counts-toward-input-budget", b'\xef\xbb\xbf' + original + b' ' * (MAX_BYTES - len(original)), "preparse-invalid"
    yield "generated:BOM-valid", b'\xef\xbb\xbf' + original, "schema-valid"

def main():
    schema = parse_exact(SCHEMA.read_bytes())
    assert schema["$schema"] == DIALECT and schema["$id"] == SCHEMA_ID
    audit_local_schema(schema)
    Draft202012Validator.check_schema(schema)
    print("PASS Draft 2020-12 meta-schema")

    retrieved = []
    def deny(uri):
        retrieved.append(uri)
        raise NoSuchResource(ref=uri)
    registry = Registry(retrieve=deny)
    validator = ExactValidator(schema, registry=registry)
    failures = 0
    total = 0
    for name, data, expected in [*fixture_cases(), *generated_cases()]:
        total += 1
        actual = classify(data, validator)
        ok = actual == expected
        failures += not ok
        print(f"{'PASS' if ok else 'FAIL'} {name}: {actual} (expected {expected})")
    # No legitimate schema or instance should trigger retrieval. Exercise
    # a separate synthetic external reference to verify fail-closed behavior.
    if retrieved:
        print("FAIL local schema attempted external retrieval")
        failures += 1
    try:
        ExactValidator({"$ref": "https://example.invalid/blocked"}, registry=registry).validate({})
        print("FAIL synthetic external reference was accepted")
        failures += 1
    except Exception:
        if retrieved == ["https://example.invalid/blocked"]:
            print("PASS offline registry denied synthetic external reference")
        else:
            print("FAIL synthetic reference was not intercepted as expected")
            failures += 1
    print(f"{total} case assertions, {failures} failures")
    return int(failures != 0)

if __name__ == "__main__":
    raise SystemExit(main())
