#!/usr/bin/env python3
"""Health of the documentation.

Three checks, where the documentation can lie without anyone noticing:

  1. relative markdown links   `](path.md)`        → does the target exist?
  2. anchors                   `](file.md#x)`      → does the heading exist?
  3. repository paths cited    in the text AND in the code blocks

The third is the most useful: a path cited in a code block stays invisible
to a markdown link checker, and therefore survives every reorganisation.

    python3 scripts/check-docs.py                       # all the docs
    python3 scripts/check-docs.py docs/reference/frontend.md

Non-zero exit if at least one problem is found.
"""
import os
import pathlib
import posixpath
import re
import sys

REPO = pathlib.Path(__file__).resolve().parents[1]

# Roots that designate a path of the repository.
ROOTS = ('backend/', 'frontend/', 'docs/', 'scripts/', '.github/', 'changelog.d/')
BARE = ('docker-compose.yml', 'README.md')

# Generic tokens: templates, globs, examples.
PLACEHOLDER = re.compile(r'[<>*{}$]|\.\.\.|YYYY|000X|:\w+$')

PATH_TOKEN = re.compile(r'(?<![\w./-])((?:\.?[\w.-]+/)+[\w.-]+)')
MD_LINK = re.compile(r'\]\(([^)]+)\)')

# One journal entry per subject (protocol § 3).
JOURNAL = re.compile(r'^\d{4}-\d{2}-\d{2}-[a-z0-9][a-z0-9-]*\.md$')

# Deliberate references to what NO LONGER EXISTS — the sentence says precisely that the
# path has disappeared (ADRs and findings describe the former tree).
INTENTIONNEL = {
    'docs/rules.md',            # became docs/reference/business-rules.md (2026-10-06, then renamed)
    'docs/architecture.md',     # became docs/reference/architecture.md (2026-10-06)
}


def slug(title):
    """GitHub anchor identifier: lower case, punctuation removed, spaces → hyphens."""
    s = re.sub(r'[^\w\s-]', '', title.strip().lower(), flags=re.UNICODE)
    return s.replace(' ', '-')


def headings(text):
    out, fence = set(), False
    for line in text.split('\n'):
        if line.lstrip().startswith('```'):
            fence = not fence
            continue
        if fence:
            continue
        m = re.match(r'^#{1,6}\s+(.*)', line)
        if m:
            out.add(slug(m.group(1)))
    return out


def main(argv):
    os.chdir(REPO)
    files = argv or sorted(str(p) for p in pathlib.Path('docs').rglob('*.md')) + ['README.md']
    texts = {f: pathlib.Path(f).read_text(encoding='utf-8') for f in files if pathlib.Path(f).is_file()}

    problems = []
    n_links = n_anchors = n_paths = 0

    for f, text in texts.items():
        base = posixpath.dirname(f)

        for m in MD_LINK.finditer(text):
            target = m.group(1).split(' ')[0]
            if re.match(r'^(https?:|mailto:|tel:|#)', target):
                continue
            path, _, frag = target.partition('#')
            path = path.replace('%20', ' ')
            if path:
                n_links += 1
                resolved = posixpath.normpath(posixpath.join(base, path))
                if not os.path.exists(resolved):
                    problems.append(f'{f}  lien cassé          → {target}')
                    continue
            else:
                resolved = f
            if frag:
                n_anchors += 1
                if resolved in texts and slug(frag) not in headings(texts[resolved]):
                    problems.append(f'{f}  ancre inexistante   → {target}')

        if '/archives/journaux/' in f and not JOURNAL.match(posixpath.basename(f)):
            problems.append(f'{f}  nom attendu         → AAAA-MM-JJ-identifiant.md')

        # The archives are dated records: they necessarily cite files
        # moved or deleted since. Their markdown links stay checked.
        if '/archives/' in f:
            continue

        seen = set()
        for i, line in enumerate(text.split('\n'), 1):
            for m in PATH_TOKEN.finditer(re.sub(r'https?://\S+', ' ', line)):
                tok = m.group(1).rstrip('.,;:)').lstrip('./')
                if tok in seen or PLACEHOLDER.search(tok):
                    continue
                if not (tok.startswith(ROOTS) or tok in BARE):
                    continue
                seen.add(tok)
                n_paths += 1
                if not os.path.exists(tok) and tok not in INTENTIONNEL:
                    problems.append(f'{f}:{i}  chemin introuvable  → {tok}')

    for p in problems:
        print(p)
    print(f'\n{len(texts)} fichiers · {n_links} liens · {n_anchors} ancres · {n_paths} chemins cités')
    print('✔ aucun problème' if not problems else f'✖ {len(problems)} problème(s)')
    return 1 if problems else 0


if __name__ == '__main__':
    sys.exit(main(sys.argv[1:]))
