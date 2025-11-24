#!/usr/bin/env python3
import os
import datetime
import click

# File extension -> comment prefix
COMMENT_PREFIXES = {
    ".cs": "// ",
    ".shader": "// ",
    ".shadergraph": "# ",
    ".mat": "# ",
}

TARGET_EXTENSIONS = set(COMMENT_PREFIXES.keys())


def build_license_header(name: str, year: int, comment_prefix: str) -> str:
    """Build the license header string with proper comment prefixes."""
    lines = [
        f"Copyright (C) {year}  {name}",
        "",
        "This program is free software: you can redistribute it and/or modify",
        "it under the terms of the GNU General Public License as published by",
        "the Free Software Foundation, either version 3 of the License, or",
        "(at your option) any later version.",
        "",
        "This program is distributed in the hope that it will be useful,",
        "but WITHOUT ANY WARRANTY; without even the implied warranty of",
        "MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the",
        "GNU General Public License for more details.",
        "",
        "You should have received a copy of the GNU General Public License",
        "along with this program.  If not, see <https://www.gnu.org/licenses/>.",
        "",
    ]

    commented_lines = [comment_prefix + line if line else comment_prefix.strip() for line in lines]
    # Add an empty line after header
    return "\n".join(commented_lines) + "\n\n"


def has_gpl_header(content: str) -> bool:
    """Naive check to avoid inserting the header multiple times."""
    return "GNU General Public License" in content[:2000]


def process_file(path: str, name: str, year: int) -> None:
    ext = os.path.splitext(path)[1].lower()
    if ext not in TARGET_EXTENSIONS:
        return

    comment_prefix = COMMENT_PREFIXES[ext]

    try:
        with open(path, "r", encoding="utf-8") as f:
            original = f.read()
    except (UnicodeDecodeError, OSError) as e:
        click.echo(f"Skipping {path} (cannot read: {e})")
        return

    if has_gpl_header(original):
        click.echo(f"Already licensed: {path}")
        return

    header = build_license_header(name, year, comment_prefix)
    new_content = header + original

    try:
        with open(path, "w", encoding="utf-8") as f:
            f.write(new_content)
    except OSError as e:
        click.echo(f"Failed to write {path}: {e}")
        return

    click.echo(f"Updated: {path}")


@click.command()
@click.option(
    "-n",
    "--name",
    "author_name",
    required=True,
    help="Name of the author to use in the license header.",
)
@click.argument(
    "root",
    type=click.Path(exists=True, file_okay=False, dir_okay=True),
    default=".",
    required=False,
)
def main(author_name: str, root: str):
    """
    Apply GPLv3 license notice as a comment to all source files in the tree.

    Processes: *.shader, *.cs, *.shadergraph, *.mat
    """
    year = datetime.date.today().year
    click.echo(f"Applying GPLv3 header for '{author_name}' ({year}) under: {root}")

    for dirpath, dirnames, filenames in os.walk(root):
        for filename in filenames:
            ext = os.path.splitext(filename)[1].lower()
            if ext in TARGET_EXTENSIONS:
                full_path = os.path.join(dirpath, filename)
                process_file(full_path, author_name, year)


if __name__ == "__main__":
    main()

