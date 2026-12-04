using Bunit;
using Microsoft.Extensions.DependencyInjection;
using System.Linq;
using Xunit;

namespace Radzen.Blazor.Tests
{
    public class NotificationCenterTests
    {
        [Fact]
        public void Notify_AddsMessageToHistoryNewestFirst()
        {
            var service = new NotificationService();

            service.Notify(NotificationSeverity.Info, "First");
            service.Notify(NotificationSeverity.Error, "Second");

            Assert.Equal(new[] { "Second", "First" }, service.History.Select(item => item.Message.Summary));
            Assert.Equal(2, service.UnreadCount);
        }

        [Fact]
        public void Notify_MergesIdenticalMessages()
        {
            var service = new NotificationService();

            service.Notify(NotificationSeverity.Error, "Printer is offline", "PRN-04");
            service.Notify(NotificationSeverity.Info, "Order shipped");
            service.MarkAllAsRead();
            service.Notify(NotificationSeverity.Error, "Printer is offline", "PRN-04");

            var item = service.History[0];
            Assert.Equal(2, service.History.Count);
            Assert.Equal("Printer is offline", item.Message.Summary);
            Assert.Equal(2, item.Count);
            Assert.False(item.IsRead);
            Assert.Equal(1, service.UnreadCount);
        }

        [Fact]
        public void Notify_DoesNotMergeMessagesWithDifferentSeverityOrDetail()
        {
            var service = new NotificationService();

            service.Notify(NotificationSeverity.Error, "Printer", "PRN-04");
            service.Notify(NotificationSeverity.Warning, "Printer", "PRN-04");
            service.Notify(NotificationSeverity.Error, "Printer", "PRN-05");

            Assert.Equal(3, service.History.Count);
        }

        [Fact]
        public void Notify_SkipsMessagesNotKeptInHistory()
        {
            var service = new NotificationService();

            service.Notify(new NotificationMessage { Summary = "Saved", KeepInHistory = false });

            Assert.Single(service.Messages);
            Assert.Empty(service.History);
        }

        [Fact]
        public void ClearingMessages_KeepsHistory()
        {
            var service = new NotificationService();

            service.Notify(NotificationSeverity.Error, "Printer is offline");
            service.Messages.Clear();

            Assert.Single(service.History);
        }

        [Fact]
        public void MaxHistoryItems_RemovesOldestItems()
        {
            var service = new NotificationService { MaxHistoryItems = 2 };

            service.Notify(NotificationSeverity.Info, "1");
            service.Notify(NotificationSeverity.Info, "2");
            service.Notify(NotificationSeverity.Info, "3");

            Assert.Equal(new[] { "3", "2" }, service.History.Select(item => item.Message.Summary));

            service.MaxHistoryItems = 1;
            Assert.Equal("3", Assert.Single(service.History).Message.Summary);

            service.MaxHistoryItems = 0;
            service.Notify(NotificationSeverity.Info, "4");
            Assert.Empty(service.History);
        }

        [Fact]
        public void RemoveFromHistory_And_ClearHistory_RaiseHistoryChanged()
        {
            var service = new NotificationService();
            var changes = 0;
            service.HistoryChanged += () => changes++;

            service.Notify(NotificationSeverity.Info, "1");
            service.Notify(NotificationSeverity.Info, "2");
            service.RemoveFromHistory(service.History[0]);
            Assert.Equal("1", Assert.Single(service.History).Message.Summary);

            service.ClearHistory();
            Assert.Empty(service.History);
            Assert.Equal(4, changes);
        }

        [Fact]
        public void NotificationCenter_ShowsUnreadBadgeColoredByMostSevereItem()
        {
            using var ctx = CreateContext();
            var service = ctx.Services.GetRequiredService<NotificationService>();
            var component = ctx.RenderComponent<RadzenNotificationCenter>();

            Assert.Empty(component.FindAll(".rz-notification-center-badge"));

            service.Notify(NotificationSeverity.Info, "Order shipped");
            service.Notify(NotificationSeverity.Error, "Printer is offline");

            component.WaitForAssertion(() =>
            {
                var badge = component.Find(".rz-notification-center-badge");
                Assert.Equal("2", badge.TextContent);
                Assert.Contains("rz-badge-danger", badge.ClassList);
                Assert.Equal("Notifications, 2 unread", component.Find(".rz-notification-center-button").GetAttribute("aria-label"));
            });
        }

        [Fact]
        public void NotificationCenter_ListsHistoryFilteredBySeverity()
        {
            using var ctx = CreateContext();
            var service = ctx.Services.GetRequiredService<NotificationService>();
            service.Notify(NotificationSeverity.Error, "Printer is offline", "PRN-04");
            service.Notify(NotificationSeverity.Error, "Printer is offline", "PRN-04");
            service.Notify(NotificationSeverity.Success, "Label printed");

            var component = ctx.RenderComponent<RadzenNotificationCenter>(parameters => parameters
                .Add(p => p.Severities, new[] { NotificationSeverity.Error }));
            component.Find(".rz-notification-center-button").Click();

            var item = Assert.Single(component.FindAll(".rz-notification-center-item"));
            Assert.Contains("Printer is offline", item.TextContent);
            Assert.Contains("×2", item.TextContent);

            component.Find(".rz-notification-center-remove").Click();

            Assert.Empty(component.FindAll(".rz-notification-center-item"));
            Assert.Equal("Label printed", Assert.Single(service.History).Message.Summary);
        }

        [Fact]
        public void NotificationCenter_ClickingAnItemInvokesTheMessageClick()
        {
            using var ctx = CreateContext();
            var service = ctx.Services.GetRequiredService<NotificationService>();
            NotificationMessage clicked = null;
            service.Notify(new NotificationMessage { Summary = "Order shipped", Payload = 10248, Click = message => clicked = message });

            var component = ctx.RenderComponent<RadzenNotificationCenter>();
            component.Find(".rz-notification-center-button").Click();
            component.Find(".rz-notification-center-item-content").Click();

            Assert.Equal(10248, clicked?.Payload);
        }

        static TestContext CreateContext()
        {
            var ctx = new TestContext();
            ctx.JSInterop.Mode = JSRuntimeMode.Loose;
            ctx.Services.AddScoped<NotificationService>();
            return ctx;
        }
    }
}
