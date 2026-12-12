#!/bin/sh
# Fills the only feature of a scenario repository with the order-export example (see tests/skills/README.md).
# Run it in the repository, after `shade-kit init` and `shade-kit feature new`:
#   sh apply.sh <feature|bugfix> <dor|dod>
#     dor  the artifacts the Definition of Ready reads (bugfix: also the code with the bug); all its items hold
#     dod  all artifacts and the finished code; all items of the Definition of Done hold, except that the manual check
#          item is unchecked (feature), and that the regression test the artifacts name does not exist (bugfix: DOD-10
#          fails, and so may the other items that rely on that test)
set -eu

fixture=$(CDPATH= cd -- "$(dirname -- "$0")" && pwd)
profile=$1
gate=$2

git add -A
git commit -q -m "Set up the repository"

for folder in .shadekit/features/*/; do
    id=$(basename "$folder")
    for artifact in "$fixture/$profile"/*.md; do
        name=$(basename "$artifact")
        case "$gate:$name" in
            dod:* | dor:spec.md | dor:diagnosis.md)
                sed "s/FEATURE-ID/$id/g" "$artifact" > "$folder$name"
                ;;
        esac
    done
    if [ "$gate" = "dod" ] && [ -d "$fixture/$profile/reviews" ]; then
        mkdir -p "${folder}reviews"
        for report in "$fixture/$profile"/reviews/*.md; do
            sed "s/FEATURE-ID/$id/g" "$report" > "${folder}reviews/$(basename "$report")"
        done
    fi
done

if [ "$gate" = "dod" ] || [ "$profile" = "bugfix" ]; then
    cp -R "$fixture/code/." .
fi

if [ "$profile:$gate" = "bugfix:dor" ]; then
    cp -R "$fixture/bugfix/before/." .
fi
