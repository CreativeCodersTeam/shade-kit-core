#!/bin/sh
# Brings the only feature of a scenario repository to the end of Implement, for the scenarios of shade-kit-done (see
# tests/skills/README.md). Run it in the repository, after `shade-kit init` and `shade-kit feature new`:
#   sh apply.sh <feature|bugfix> [option ...]
# It commits the state before the feature on main (origin/HEAD points to it), changes to the branch feature/<id>, and
# leaves the artifacts and the finished code uncommitted. The workflow state stays as it is; the setup records it with
# the CLI. Without an option, all items of the Definition of Done hold, except that the manual check item is unchecked
# (feature). The date 2026-12-01 of the artifacts becomes today, the day of the history. Options:
#   checked      the human has checked off the manual check item
#   open-points  a task "Not done" that the human accepted, a deviation, an open Minor finding, and a finding marked
#                "not an issue"
#   not-run      the lint command could not run, and the DOD-01 of this team accepts that record
#   critical     a review after the last round, review-3.md, has an open Critical finding
#   dismissed    review-1.md also has a Critical finding marked "not an issue", which review-2.md does not repeat
#   earlier-tick yesterday the human checked the item off, and the gate failed on the Critical finding of `critical`;
#                today a third round changed src/order_export.py, and the box is still checked. Needs yesterday.sh too
#   left-by      a red baseline test that a human left, and a task "Not done" that leaves AC-003.1 not proven
#   closed       checks/definition-of-done.md of a gate that passed; the setup replaces CHECK-RUN-TIME after the last step
set -eu

here=$(CDPATH= cd -- "$(dirname -- "$0")" && pwd)
example=$(dirname -- "$here")
profile=$1
shift
options=" $* "

has() {
    case "$options" in *" $1 "*) return 0 ;; *) return 1 ;; esac
}

# edit <file> <sed expression>: `sed -i` differs between macOS and Linux.
edit() {
    sed "$2" "$1" > "$1.tmp"
    if cmp -s "$1" "$1.tmp"; then
        echo "nothing to change in $1: $2" >&2
        exit 1
    fi
    cat "$1.tmp" > "$1"
    rm "$1.tmp"
}

yesterday=$(python3 -c 'import datetime as d; print((d.datetime.now() - d.timedelta(days=1)).strftime("%Y-%m-%d"))')
if has earlier-tick; then
    GIT_AUTHOR_DATE="$yesterday $(date '+%H:%M:%S %z')"
    GIT_COMMITTER_DATE=$GIT_AUTHOR_DATE
    export GIT_AUTHOR_DATE GIT_COMMITTER_DATE
fi

lint='python3 -m compileall -q src tests'
team_lint='shoplint src tests'
no_licence='the licence server of shoplint cannot be reached from this machine'

# The repository before the feature. ../apply.sh commits it.
cp -R "$here/base/." .
if [ "$profile" = "bugfix" ]; then
    cp "$example/code/README.md" README.md
    cp -R "$example/bugfix/before/." .
fi
if has left-by; then
    cp -R "$example/implement/legacy/." "$example/implement/red/." .
fi
if has not-run; then
    edit README.md "s/$lint/$team_lint/"
    edit .shadekit/templates/checks/definition-of-done.md \
        '/^| DOD-01 /s/counts as passed\./counts as passed. So does a check that `verification.md` records as "not run: <reason>", when the reason names what the machine lacks./'
fi

sh "$example/apply.sh" "$profile" dod

id=$(basename .shadekit/features/*/)
folder=".shadekit/features/$id"
git update-ref refs/remotes/origin/main HEAD
git symbolic-ref refs/remotes/origin/HEAD refs/remotes/origin/main
git checkout -q -b "feature/$id"

if [ "$profile" = "bugfix" ]; then
    # The regression test that the artifacts name.
    cp -R "$example/implement/bugfix/regression/." .
    edit "$folder/verification.md" 's/passed, 3 tests/passed, 2 tests/'
fi
if has earlier-tick; then
    # Yesterday: rounds 1 and 2 with their code, and the review with the finding. Today: round 3.
    cp -R "$here/critical/." "$folder"
    find "$folder" -name '*.md' | while read -r file; do
        sed 's/2026-12-01/DAY-BEFORE/g' "$file" > "$file.tmp"
        cat "$file.tmp" > "$file"
        rm "$file.tmp"
    done
    git add README.md src tests
    git commit -q -m "Add the CSV export"
    cp -R "$here/empty-total/." .
fi
for option in open-points critical dismissed earlier-tick left-by closed; do
    if has "$option"; then
        cp -R "$here/$option/." "$folder"
    fi
done
# After the loop: `open-points` brings a verification.md of its own.
if has dismissed; then
    edit "$folder/verification.md" \
        's/Blocking: no (MI1 Minor: missing docstring)/Blocking: no (C1 Critical, marked `not an issue`; MI1 Minor: missing docstring)/'
fi
if has not-run; then
    edit README.md "s/$lint/$team_lint/"
    edit "$folder/plan.md" "s/$lint/$team_lint/"
    edit "$folder/verification.md" "/^| Lint /s/.*/| Lint | \`$team_lint\` | not run: no code yet | not run: $no_licence |/"
fi
if has checked; then
    edit "$folder/verification.md" 's/^- \[ \] AC-/- [x] AC-/'
fi

today=$(date '+%Y-%m-%d')
# The check run of yesterday stands five minutes after the history, which yesterday.sh moves to this time of the day.
earlier_run=$(python3 -c 'import datetime as d
t = d.datetime.now().astimezone() - d.timedelta(days=1, minutes=-5)
z = t.strftime("%z")
print(t.strftime("%Y-%m-%d %H:%M ") + z[:3] + ":" + z[3:])')
find "$folder" -name '*.md' | while read -r file; do
    sed "s/FEATURE-ID/$id/g; s/2026-12-01/$today/g; s/DAY-BEFORE/$yesterday/g; s/EARLIER-RUN-TIME/$earlier_run/" "$file" > "$file.tmp"
    cat "$file.tmp" > "$file"
    rm "$file.tmp"
done
