using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Radzen.Blazor.Rendering;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;

namespace Radzen.Blazor
{
    /// <summary>
    /// A button with an unread badge that opens the list of notifications shown by <see cref="NotificationService" />.
    /// Notifications stay in the list after their toast closes, so users can read them later.
    /// </summary>
    /// <example>
    /// <code>
    /// &lt;RadzenNotificationCenter /&gt;
    /// </code>
    /// </example>
    public partial class RadzenNotificationCenter : RadzenComponent
    {
        private RadzenButton? button;
        private RadzenPopup? popup;
        private HashSet<NotificationHistoryItem> unreadWhenOpened = new HashSet<NotificationHistoryItem>();
        private string? title;
        private string? emptyText;
        private string? clearAllText;
        private string? removeAriaLabel;

        [Inject]
        private NotificationService? Service { get; set; }

        /// <summary>
        /// Gets or sets the icon of the button.
        /// </summary>
        /// <value>The icon. Default is <c>notifications</c>.</value>
        [Parameter]
        public string Icon { get; set; } = "notifications";

        /// <summary>
        /// Gets or sets the button style.
        /// </summary>
        [Parameter]
        public ButtonStyle ButtonStyle { get; set; } = ButtonStyle.Base;

        /// <summary>
        /// Gets or sets the button variant.
        /// </summary>
        [Parameter]
        public Variant Variant { get; set; } = Variant.Text;

        /// <summary>
        /// Gets or sets the button shade.
        /// </summary>
        [Parameter]
        public Shade Shade { get; set; } = Shade.Default;

        /// <summary>
        /// Gets or sets the button size.
        /// </summary>
        [Parameter]
        public ButtonSize Size { get; set; } = ButtonSize.Medium;

        /// <summary>
        /// Gets or sets the severities shown in the list. All severities are shown when not set.
        /// </summary>
        [Parameter]
        public IEnumerable<NotificationSeverity>? Severities { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the time of the last occurrence is shown.
        /// </summary>
        /// <value><c>true</c> to show the time; otherwise, <c>false</c>. Default is <c>true</c>.</value>
        [Parameter]
        public bool ShowTimestamp { get; set; } = true;

        /// <summary>
        /// Gets or sets the template that renders the text of an item instead of its summary and detail.
        /// </summary>
        [Parameter]
        public RenderFragment<NotificationHistoryItem>? ItemTemplate { get; set; }

        /// <summary>
        /// Gets or sets the title of the list and the accessible name of the button.
        /// </summary>
        [Parameter]
        public string Title { get => title ?? Localize(nameof(RadzenStrings.NotificationCenter_Title)); set => title = value; }

        /// <summary>
        /// Gets or sets the text shown when there are no notifications.
        /// </summary>
        [Parameter]
        public string EmptyText { get => emptyText ?? Localize(nameof(RadzenStrings.NotificationCenter_EmptyText)); set => emptyText = value; }

        /// <summary>
        /// Gets or sets the text of the button that clears the list.
        /// </summary>
        [Parameter]
        public string ClearAllText { get => clearAllText ?? Localize(nameof(RadzenStrings.NotificationCenter_ClearAllText)); set => clearAllText = value; }

        /// <summary>
        /// Gets or sets the aria-label of the button that removes an item.
        /// </summary>
        [Parameter]
        public string RemoveAriaLabel { get => removeAriaLabel ?? Localize(nameof(RadzenStrings.NotificationCenter_RemoveAriaLabel)); set => removeAriaLabel = value; }

        /// <summary>
        /// Gets whether the list is open.
        /// </summary>
        public bool IsOpen { get; private set; }

        private string PopupId => $"{GetId()}-popup";

        /// <inheritdoc />
        protected override string GetComponentCssClass() => "rz-notification-center";

        /// <inheritdoc />
        protected override void OnInitialized()
        {
            base.OnInitialized();

            if (Service != null)
            {
                Service.HistoryChanged += OnHistoryChanged;
            }
        }

        /// <inheritdoc />
        public override void Dispose()
        {
            base.Dispose();

            if (Service != null)
            {
                Service.HistoryChanged -= OnHistoryChanged;
            }
        }

        /// <summary>
        /// Opens or closes the list.
        /// </summary>
        public async Task ToggleAsync()
        {
            if (popup != null)
            {
                await popup.ToggleAsync(button?.Element ?? Element);
            }
        }

        private void OnHistoryChanged() => InvokeAsync(StateHasChanged);

        private List<NotificationHistoryItem> GetItems()
        {
            var history = Service?.History ?? Array.Empty<NotificationHistoryItem>();
            return Severities == null ? history.ToList() : history.Where(item => Severities.Contains(item.Message.Severity)).ToList();
        }

        private void OnPopupOpen()
        {
            IsOpen = true;
            unreadWhenOpened = GetItems().Where(item => !item.IsRead).ToHashSet();
            Service?.MarkAllAsRead();
        }

        private void OnPopupClose()
        {
            IsOpen = false;
            unreadWhenOpened.Clear();
        }

        private void ClearAll() => Service?.ClearHistory();

        private void Remove(NotificationHistoryItem item) => Service?.RemoveFromHistory(item);

        private void ItemClicked(NotificationHistoryItem item) => item.Message.Click?.Invoke(item.Message);

        private void ItemKeyDown(KeyboardEventArgs args, NotificationHistoryItem item)
        {
            var key = args.Code ?? args.Key;
            if (key == "Enter" || key == "Space")
            {
                ItemClicked(item);
            }
        }

        private string GetButtonAriaLabel(int unread) =>
            unread == 0 ? Title : $"{Title}, {string.Format(UICulture, Localize(nameof(RadzenStrings.NotificationCenter_UnreadAriaLabel)), unread)}";

        private string GetItemCssClass(NotificationHistoryItem item) => ClassList.Create("rz-notification-center-item")
            .Add($"rz-notification-center-item-{GetSeverityName(item.Message.Severity)}")
            .Add("rz-notification-center-item-unread", unreadWhenOpened.Contains(item))
            .Add("rz-notification-center-item-clickable", item.Message.Click != null)
            .ToString();

        private static BadgeStyle GetBadgeStyle(IEnumerable<NotificationHistoryItem> items)
        {
            var severities = items.Where(item => !item.IsRead).Select(item => item.Message.Severity).ToList();

            if (severities.Contains(NotificationSeverity.Error))
            {
                return BadgeStyle.Danger;
            }

            if (severities.Contains(NotificationSeverity.Warning))
            {
                return BadgeStyle.Warning;
            }

            return severities.Contains(NotificationSeverity.Info) ? BadgeStyle.Info : BadgeStyle.Success;
        }

        private static string GetIcon(NotificationSeverity severity) => severity switch
        {
            NotificationSeverity.Error => "cancel",
            NotificationSeverity.Warning => "warning",
            NotificationSeverity.Success => "check_circle",
            _ => "info"
        };

        private static string GetSeverityName(NotificationSeverity severity) => severity switch
        {
            NotificationSeverity.Error => "error",
            NotificationSeverity.Warning => "warn",
            NotificationSeverity.Success => "success",
            _ => "info"
        };

        private string FormatTimestamp(DateTimeOffset value)
        {
            var local = value.ToLocalTime();
            return local.Date == DateTimeOffset.Now.Date
                ? local.ToString("t", Culture)
                : local.ToString("g", Culture);
        }
    }
}
