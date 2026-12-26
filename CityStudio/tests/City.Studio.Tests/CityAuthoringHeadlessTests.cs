using Avalonia.Controls;
using Avalonia.Headless.NUnit;
using Avalonia.Interactivity;
using Avalonia.Threading;
using City.ProjectFiles;
using City.Core;
using NUnit.Framework;

namespace City.Studio.Tests;

[Platform("Win")]
public sealed class CityAuthoringHeadlessTests
{
    [AvaloniaTest]
    public void Selection_navigation_and_dialog_follow_the_active_document()
    {
        var root = Directory.CreateTempSubdirectory("city-ui-").FullName;
        var path = Path.Combine(root, "town.city.json");
        try
        {
            File.WriteAllBytes(path, CityProjectCodec.TryEncode(CityGenerator.TryGenerate(0).Document).Bytes!);
            var session = new CitySession();
            Assert.That(session.Open(path).Succeeded, Is.True);
            var window = new MainWindow(session);
            window.Show();
            try
            {
                window.PublishCurrentSnapshot();
                var snapshot = session.Current!;
                var block = CitySelection.FindById(snapshot, "b-0-0")!;
                window.ElementsList.SelectedItem = window.ElementsList.ItemsSource!.Cast<CitySelectionItem>().Single(i => i.Id == block.Id);
                Dispatcher.UIThread.RunJobs();
                Assert.That(window.AuthorButton.IsEnabled, Is.True);
                window.AuthorButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Dispatcher.UIThread.RunJobs();
                Assert.That(window.ActiveAuthorDialog?.Title, Does.Contain("Block"));
                window.ActiveAuthorDialog!.Close();
                Dispatcher.UIThread.RunJobs();

                window.SelectById(snapshot, "f-0-0-0-0");
                Assert.That(window.AuthorButton.IsEnabled, Is.True);
                window.AuthorButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Dispatcher.UIThread.RunJobs();
                Assert.That(window.ActiveAuthorDialog?.Title, Does.Contain("Building"));
                window.ActiveAuthorDialog!.Close();
                Dispatcher.UIThread.RunJobs();
                var lot = window.RelatedLinks.Children.OfType<Button>().Single(b => b.Content!.ToString()!.StartsWith("Lot:", StringComparison.Ordinal));
                lot.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Assert.That(window.AuthorButton.IsEnabled, Is.False);
                window.BackButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Assert.That(window.AuthorButton.IsEnabled, Is.True);
                window.SelectById(snapshot, null);
                Assert.That(window.AuthorButton.IsEnabled, Is.False);
                Assert.That(session.Generate("1").Succeeded, Is.True);
                window.PublishCurrentSnapshot();
                Assert.That(window.AuthorButton.IsEnabled, Is.False);
                window.SelectById(session.Current!, "f-0-0-0-0");
                Assert.That(window.AuthorButton.IsEnabled, Is.False);
            }
            finally { window.Close(); }
            using var reopened = new CitySession();
            File.WriteAllText(Path.Combine(root, "town.city.authoring.json"), "invalid");
            Assert.That(reopened.Open(path).Succeeded, Is.True);
            var readOnly = new MainWindow(reopened);
            readOnly.Show();
            try
            {
                readOnly.PublishCurrentSnapshot();
                readOnly.SelectById(reopened.Current!, "f-0-0-0-0");
                Assert.That(readOnly.AuthorButton.IsEnabled, Is.False);
            }
            finally { readOnly.Close(); }
            File.Delete(Path.Combine(root, "town.city.authoring.json"));
            File.WriteAllText(Path.Combine(root, ".town.city.authoring.json.city2-recovery-" + Guid.NewGuid().ToString("N")), "recovery");
            using var recovering = new CitySession();
            Assert.That(recovering.Open(path).Succeeded, Is.True);
            var recoveryWindow = new MainWindow(recovering);
            recoveryWindow.Show();
            try
            {
                recoveryWindow.PublishCurrentSnapshot();
                recoveryWindow.SelectById(recovering.Current!, "b-0-0");
                Assert.That(recovering.RecoveryRequired, Is.True);
                Assert.That(recoveryWindow.AuthorButton.IsEnabled, Is.False);
            }
            finally { recoveryWindow.Close(); }
        }
        finally { Directory.Delete(root, recursive: true); }
    }
}
