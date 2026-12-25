namespace Repro;

public static class MauiProgram
{
	public static MauiApp CreateMauiApp()
	{
		PopoverDatePicker.AddMapping();
		return MauiApp.CreateBuilder().UseMauiApp<App>().Build();
	}
}

public class App : Application
{
	protected override Window CreateWindow(IActivationState? activationState)
	{
		var automatedCase = Environment.GetEnvironmentVariable("REPRO_CASE");
		return new(automatedCase is null ? CreatePage() : AutomatedCase.CreatePage(automatedCase)) { Width = 700, Height = 700 };
	}

	static ContentPage CreatePage()
	{
		var datePicker = new DatePicker();
		var timePicker = new TimePicker();
		var popoverDatePicker = new PopoverDatePicker();

		var layout = new VerticalStackLayout { Padding = 40, Spacing = 8 };

		AddPicker("DatePicker", datePicker, () => datePicker.IsOpen = true, () => datePicker.IsOpen,
			countOpened => datePicker.Opened += (_, _) => countOpened());
		AddPicker("TimePicker", timePicker, () => timePicker.IsOpen = true, () => timePicker.IsOpen,
			countOpened => timePicker.Opened += (_, _) => countOpened());
		AddPicker("DatePicker with the workaround", popoverDatePicker, () => popoverDatePicker.IsOpen = true, () => popoverDatePicker.IsOpen,
			countOpened => popoverDatePicker.Opened += (_, _) => countOpened());

		return new() { Content = layout };

		void AddPicker(string name, View picker, Action open, Func<bool> isOpen, Action<Action> subscribeToOpened)
		{
			var openedCount = 0;
			var state = new Label();
			var button = new Button { Text = $"{name}: set IsOpen = true", HorizontalOptions = LayoutOptions.Start };
			picker.HorizontalOptions = LayoutOptions.Start;

			button.Clicked += (_, _) => open();
			picker.PropertyChanged += (_, _) => ShowState();
			subscribeToOpened(() =>
			{
				openedCount++;
				ShowState();
			});
			ShowState();

			layout.Add(picker);
			layout.Add(button);
			layout.Add(state);

			void ShowState() => state.Text = $"IsOpen: {isOpen()}, Opened raised: {openedCount}";
		}
	}
}
