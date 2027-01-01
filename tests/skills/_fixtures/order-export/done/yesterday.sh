#!/bin/sh
# Moves the only feature of a scenario repository one day back, for a scenario that begins on the day before: its ID,
# when it starts with the date of today, and the dates of feature.json. Run it in the repository after
# `shade-kit feature new` (then make the feature current again with `shade-kit feature set`), and once more after the
# last step that belongs to yesterday.
set -eu

yesterday=$(python3 -c 'import datetime as d; print((d.datetime.now() - d.timedelta(days=1)).strftime("%Y-%m-%d"))')
today=$(date '+%Y-%m-%d')
compact() { echo "$1" | tr -d '-'; }

id=$(basename .shadekit/features/*/)
new_id=$(echo "$id" | sed "s/^$(compact "$today")-/$(compact "$yesterday")-/")
if [ "$id" != "$new_id" ]; then
    mv ".shadekit/features/$id" ".shadekit/features/$new_id"
fi
file=".shadekit/features/$new_id/feature.json"
sed "s/$id/$new_id/g; s/\"${today}T/\"${yesterday}T/g" "$file" > "$file.tmp"
cat "$file.tmp" > "$file"
rm "$file.tmp"
