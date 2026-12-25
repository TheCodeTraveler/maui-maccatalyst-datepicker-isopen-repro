#!/usr/bin/env bash
# usage: check.sh <folder with the logs of run.sh> <idiom the app must run in: Pad or Mac>
# BUG: the bug shows. CONTROL: a click works and is seen in the log. FIX: what the workaround must do.
results="$1"
idiom="active=True idiom=$2 "
calendar="_NSDatePickerOverlayPanel"
field_selected="firstResponder=_UIDatePickerMacCompactViewTextField "
nothing_open="presented=none visibleWindows=1 "
popover="popoverCalendar=visible"
failed=0

# usage: expect <description> <case> <start of the log line> <text the log line must contain>...
expect() {
    local description="$1" case="$2" start="$3" line text result=OK
    shift 3
    line=$(grep -aF "ISOPEN $case $start" "$results/$case.log" | tail -1)
    [ -n "$line" ] || result=FAIL
    grep -aq "ISOPEN $case DONE" "$results/$case.log" || result=FAIL
    for text in "$@"; do
        [[ "$line" == *"$text"* ]] || result=FAIL
    done
    echo "$result $description"
    [ "$result" = OK ] || failed=1
}

for picker in DatePicker TimePicker; do
    for way in button initializer binding; do
        expect "BUG: $picker, $way: IsOpen is true, nothing is open" $picker-$way "stage=open " "IsOpen=True opened=1 closed=0 " "$idiom" "$nothing_open"
    done
done
expect "BUG: DatePicker.Focus() returns true" DatePicker-focus "Focus() returned " "returned True"
expect "BUG: DatePicker.Focus(): IsOpen is true, nothing is open" DatePicker-focus "stage=open " "IsOpen=True opened=1 closed=0 " "$idiom" "$nothing_open"
expect "CONTROL: a click opens the DatePicker's calendar" DatePicker-click "stage=open " "IsOpen=True opened=1 closed=0 " "$idiom" "$calendar"
expect "BUG: IsOpen = false leaves the clicked calendar open" DatePicker-click "stage=closed " "IsOpen=False opened=1 closed=1 " "$idiom" "$calendar"
expect "CONTROL: a click selects a part of the TimePicker's time and opens nothing" TimePicker-click "stage=open " "$idiom" "$field_selected" "$nothing_open"
expect "FIX: IsOpen = true opens a calendar" PopoverDatePicker-button "stage=open " "IsOpen=True opened=1 closed=0 " "$idiom" "$popover"
expect "FIX: IsOpen = false closes it, and the chosen date is kept" PopoverDatePicker-button "stage=closed " "IsOpen=False opened=1 closed=1 date=2026-06-20 " "$idiom" "$nothing_open"
expect "FIX: IsOpen = true in the initializer opens a calendar" PopoverDatePicker-initializer "stage=open " "IsOpen=True opened=1 closed=0 " "$idiom" "$popover"
expect "FIX: the popover is open before the click outside" PopoverDatePicker-dismiss "stage=open " "IsOpen=True opened=1 closed=0 " "$idiom" "$popover"
expect "FIX: a click outside closes it and IsOpen is false" PopoverDatePicker-dismiss "stage=closed " "IsOpen=False opened=1 closed=1 " "$idiom" "$nothing_open"
expect "FIX: the popover is open before the handler is disconnected" PopoverDatePicker-disconnect "stage=open " "IsOpen=True opened=1 closed=0 " "$idiom" "$popover"
expect "FIX: disconnecting the handler closes it and IsOpen is false" PopoverDatePicker-disconnect "stage=closed " "IsOpen=False " "$idiom" "$nothing_open"
expect "FIX: a click opens the built-in calendar and no popover" PopoverDatePicker-click "stage=open " "IsOpen=True opened=1 closed=0 " "$idiom" "presented=none " "$calendar"

exit "$failed"
