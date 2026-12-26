#!/usr/bin/env python3
"""Prints /package/metadata/version from the single .nuspec inside the package given as the argument.

The nuspec XML namespace is ignored by matching element local names. Exits 1 if the package does not
contain exactly one .nuspec, or if the nuspec does not contain exactly one non-empty metadata version.
"""
import sys
import xml.etree.ElementTree as ET
import zipfile


def local_name(tag: str) -> str:
    return tag.rsplit("}", 1)[-1]


def fail(message: str) -> None:
    print(f"::error::{sys.argv[1]}: {message}", file=sys.stderr)
    sys.exit(1)


def main() -> None:
    with zipfile.ZipFile(sys.argv[1]) as archive:
        nuspecs = [name for name in archive.namelist() if name.endswith(".nuspec")]
        if len(nuspecs) != 1:
            fail(f"expected one .nuspec, found {len(nuspecs)}")
        root = ET.fromstring(archive.read(nuspecs[0]))

    if local_name(root.tag) != "package":
        fail(f"the nuspec root element is <{local_name(root.tag)}>, expected <package>")
    versions = [
        (element.text or "").strip()
        for metadata in root
        if local_name(metadata.tag) == "metadata"
        for element in metadata
        if local_name(element.tag) == "version"
    ]
    if len(versions) != 1:
        fail(f"expected one /package/metadata/version element, found {len(versions)}")
    if not versions[0]:
        fail("/package/metadata/version is empty")
    print(versions[0])


main()
