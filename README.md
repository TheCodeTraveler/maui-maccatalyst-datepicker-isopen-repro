# .NET MAUI: `IsOpen = true` opens no DatePicker or TimePicker on Mac Catalyst

```csharp
datePicker.IsOpen = true; // no calendar appears
// datePicker.IsOpen is true, and Opened is raised
```

Issue: https://github.com/dotnet/maui/issues/42462

## Run it

On a Mac with Apple silicon, Xcode 27.2 and the .NET 11.0.100 SDK:

```sh
dotnet workload install maui-maccatalyst --version 11.0.100.1
dotnet build -t:Run
```

Add `-p:MacIdiom=true` to run in the Mac idiom instead of the template's iPad idiom.

Click a "set IsOpen = true" button. The label under it shows `IsOpen` and how often `Opened` was raised.

## Expected and actual

| Case | Expected | Actual |
| --- | --- | --- |
| `DatePicker.IsOpen = true` from a button, the initializer or a binding | A calendar opens | Nothing opens. `IsOpen` is true and `Opened` is raised |
| `DatePicker.Focus()` | A calendar opens | Nothing opens. `Focus()` returns true, `IsOpen` is true and `Opened` is raised |
| `TimePicker.IsOpen = true` from a button, the initializer or a binding | A time picker opens, or `IsOpen` stays false | Nothing opens. `IsOpen` is true and `Opened` is raised |
| `DatePicker.IsOpen = false` while a clicked calendar is open | The calendar closes | It stays open. `IsOpen` is false |

A click on the DatePicker opens its calendar. A click on the TimePicker opens no clock; it only selects a part of the time.

## Workaround for DatePicker

[`PopoverDatePicker.cs`](Platforms/MacCatalyst/PopoverDatePicker.cs) adds to the handler's mapper. For `IsOpen = true` it shows an inline `UIDatePicker` in a popover.

Result: every check below passes in both idioms ([CI run](https://github.com/TheCodeTraveler/maui-maccatalyst-datepicker-isopen-repro/actions/runs/51865094545)).

The automated run checks whether:

- `IsOpen = true`, from a button and in the initializer, opens the popover.
- a date chosen in the popover is written to `Date`. The run sets the date from code, not with a click.
- `IsOpen = false`, a click outside and disconnecting the handler each close the popover and leave `IsOpen` false.
- a click on the picker opens only the built-in calendar.

What it doesn't do:

- It applies only to the `PopoverDatePicker` subclass.
- It doesn't close a calendar that a click opened.
- It doesn't cover TimePicker.

## Automated run

```sh
dotnet build -c Release -o app
bash ci/run.sh app/Repro.app results
bash ci/check.sh results Pad
```

For the Mac idiom, add `-p:MacIdiom=true` to the build and pass `Mac` instead of `Pad`.

`run.sh` starts the app once per case, logs the visible windows and takes a picture of the screen. The app clicks by posting a mouse event to itself, so the clicks need no permission.

The workflow runs this in both idioms. It fails when the bug doesn't show, when a click opens no calendar, or when a workaround case fails.

## Versions

- .NET SDK 11.0.100, workload set 11.0.100.1
- Microsoft.Maui.Controls 11.0.20
- Xcode 27.2, on GitHub's `xcode-27` macOS runner
