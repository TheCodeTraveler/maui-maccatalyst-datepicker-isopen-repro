#!/usr/bin/env bash
# usage: run.sh <Repro.app> <output folder>
# Runs every case in its own app and takes a picture of what is open
app="$1/Contents/MacOS/Repro"
output="$2"
mkdir -p "$output"
sw_vers | tee "$output/macos.txt"

for case in DatePicker-button DatePicker-initializer DatePicker-binding DatePicker-focus DatePicker-click \
            TimePicker-button TimePicker-initializer TimePicker-binding TimePicker-click \
            PopoverDatePicker-button PopoverDatePicker-initializer PopoverDatePicker-dismiss PopoverDatePicker-disconnect PopoverDatePicker-click; do
    log="$output/$case.log"
    REPRO_CASE=$case "$app" > "$log" 2>&1 &
    pid=$!
    pictured=false
    for _ in $(seq 1 150); do
        kill -0 $pid 2> /dev/null || break
        if ! $pictured && grep -aq "stage=open" "$log"; then
            screencapture -x "$output/$case.png"
            pictured=true
        fi
        sleep 0.2
    done
    kill -9 $pid 2> /dev/null && echo TIMEOUT >> "$log"
    wait $pid 2> /dev/null
    grep -aE "ISOPEN|TIMEOUT" "$log"
done
