using Microsoft.AspNetCore.Components;
using Radzen.Blazor;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;

namespace Radzen
{
    /// <summary>
    /// Class NotificationService. Contains various methods with options to open notifications.
    /// Should be added as scoped service in the application services and RadzenNotification should be added in application main layout.
    /// </summary>
    /// <example>
    /// <code>
    /// @inject NotificationService NotificationService
    /// &lt;RadzenButton Text="Show info notification" Click=@(args => NotificationService.Notify(new NotificationMessage { Severity = NotificationSeverity.Info, Summary = "Info Summary", Detail = "Info Detail", Duration = 4000 })) / &gt;
    /// </code>
    /// </example>
    public class NotificationService
    {
        /// <summary>
        /// Gets the messages.
        /// </summary>
        /// <value>The messages.</value>
        public ObservableCollection<NotificationMessage> Messages { get; private set; } = new ObservableCollection<NotificationMessage>();

        /// <summary>
        /// Notifies the specified message.
        /// </summary>
        /// <param name="message">The message.</param>
        public void Notify(NotificationMessage message)
        {
            ArgumentNullException.ThrowIfNull(message);

            AddToHistory(message);

            if (!Messages.Contains(message))
            {
                Messages.Add(message);
            }
        }

        private readonly List<NotificationHistoryItem> history = new List<NotificationHistoryItem>();
        private readonly object historyLock = new object();
        private int maxHistoryItems = 50;

        /// <summary>
        /// Occurs when the notification history changes.
        /// </summary>
        public event Action? HistoryChanged;

        /// <summary>
        /// Gets or sets the maximum number of items kept in <see cref="History" />. The oldest items are removed first. Set to 0 to disable the history.
        /// </summary>
        /// <value>The maximum number of history items. Default is 50.</value>
        public int MaxHistoryItems
        {
            get => maxHistoryItems;
            set
            {
                ArgumentOutOfRangeException.ThrowIfNegative(value);

                lock (historyLock)
                {
                    maxHistoryItems = value;
                    TrimHistory();
                }

                HistoryChanged?.Invoke();
            }
        }

        /// <summary>
        /// Gets the notifications shown so far, newest first. Identical notifications are merged into one item.
        /// </summary>
        public IReadOnlyList<NotificationHistoryItem> History
        {
            get
            {
                lock (historyLock)
                {
                    return history.ToArray();
                }
            }
        }

        /// <summary>
        /// Gets the number of unread history items.
        /// </summary>
        public int UnreadCount
        {
            get
            {
                lock (historyLock)
                {
                    return history.Count(item => !item.IsRead);
                }
            }
        }

        /// <summary>
        /// Marks all history items as read.
        /// </summary>
        public void MarkAllAsRead()
        {
            lock (historyLock)
            {
                foreach (var item in history)
                {
                    item.IsRead = true;
                }
            }

            HistoryChanged?.Invoke();
        }

        /// <summary>
        /// Removes all items from the history.
        /// </summary>
        public void ClearHistory()
        {
            lock (historyLock)
            {
                history.Clear();
            }

            HistoryChanged?.Invoke();
        }

        /// <summary>
        /// Removes the specified item from the history.
        /// </summary>
        /// <param name="item">The history item.</param>
        public void RemoveFromHistory(NotificationHistoryItem item)
        {
            ArgumentNullException.ThrowIfNull(item);

            lock (historyLock)
            {
                history.Remove(item);
            }

            HistoryChanged?.Invoke();
        }

        private void AddToHistory(NotificationMessage message)
        {
            if (!message.KeepInHistory)
            {
                return;
            }

            lock (historyLock)
            {
                if (maxHistoryItems == 0)
                {
                    return;
                }

                var now = DateTimeOffset.Now;
                var existing = history.FirstOrDefault(item => item.IsSameAs(message));
                if (existing != null)
                {
                    history.Remove(existing);
                    existing.Message = message;
                    existing.LastOccurred = now;
                    existing.Count++;
                    existing.IsRead = false;
                    history.Insert(0, existing);
                }
                else
                {
                    history.Insert(0, new NotificationHistoryItem(message, now));
                    TrimHistory();
                }
            }

            HistoryChanged?.Invoke();
        }

        private void TrimHistory()
        {
            if (history.Count > maxHistoryItems)
            {
                history.RemoveRange(maxHistoryItems, history.Count - maxHistoryItems);
            }
        }

        /// <summary>
        /// Notifies the specified severity.
        /// </summary>
        /// <param name="severity">The severity.</param>
        /// <param name="summary">The summary.</param>
        /// <param name="detail">The detail.</param>
        /// <param name="duration">The duration.</param>
        /// <param name="click">The click event.</param>
        public void Notify(NotificationSeverity severity, string summary,
            string detail, TimeSpan duration, Action<NotificationMessage>? click = null)
        {
            Notify(severity, summary, detail, duration.TotalMilliseconds, click);
        }

        /// <summary>
        /// Notifies the specified severity.
        /// </summary>
        /// <param name="severity">The severity.</param>
        /// <param name="summary">The summary.</param>
        /// <param name="detail">The detail.</param>
        /// <param name="duration">The duration, default of 3 seconds.</param>
        /// <param name="click">The click event.</param>
        /// <param name="closeOnClick">If true, then the notification will be closed when clicked on.</param>
        /// <param name="payload">Used to store a custom payload that can be retreived later in the click event handler.</param>
        /// <param name="close">Action to be executed on close.</param>
        public void Notify(NotificationSeverity severity = NotificationSeverity.Info, string summary = "", string detail = "", double duration = 3000, Action<NotificationMessage>? click = null, bool closeOnClick = false, object? payload = null, Action<NotificationMessage>? close = null)
        {
            var newMessage = new NotificationMessage()
            {
                Duration = duration,
                Severity = severity,
                Summary = summary,
                Detail = detail,
                Click = click,
                Close = close,
                CloseOnClick = closeOnClick,
                Payload = payload
            };

            Notify(newMessage);
        }
    }

    /// <summary>
    /// A notification kept in <see cref="NotificationService.History" />.
    /// </summary>
    public class NotificationHistoryItem
    {
        internal NotificationHistoryItem(NotificationMessage message, DateTimeOffset occurred)
        {
            Message = message;
            FirstOccurred = occurred;
            LastOccurred = occurred;
            Count = 1;
        }

        /// <summary>
        /// Gets the latest occurrence of the notification.
        /// </summary>
        public NotificationMessage Message { get; internal set; }

        /// <summary>
        /// Gets the time the notification was first shown.
        /// </summary>
        public DateTimeOffset FirstOccurred { get; }

        /// <summary>
        /// Gets the time the notification was last shown.
        /// </summary>
        public DateTimeOffset LastOccurred { get; internal set; }

        /// <summary>
        /// Gets how many times the notification was shown.
        /// </summary>
        public int Count { get; internal set; }

        /// <summary>
        /// Gets a value indicating whether the item was read.
        /// </summary>
        public bool IsRead { get; internal set; }

        internal bool IsSameAs(NotificationMessage message) =>
            Message.Severity == message.Severity
            && Message.Summary == message.Summary
            && Message.Detail == message.Detail
            && Message.SummaryContent == null && message.SummaryContent == null
            && Message.DetailContent == null && message.DetailContent == null;
    }

    /// <summary>
    /// Class NotificationMessage.
    /// </summary>
    public class NotificationMessage : IEquatable<NotificationMessage>
    {
        /// <summary>
        /// Gets or sets the duration.
        /// </summary>
        /// <value>The duration.</value>
        public double? Duration { get; set; } = 3000;
        /// <summary>
        /// Gets or sets the severity.
        /// </summary>
        /// <value>The severity.</value>
        public NotificationSeverity Severity { get; set; } = NotificationSeverity.Info;
        /// <summary>
        /// Gets or sets the summary.
        /// </summary>
        /// <value>The summary.</value>
        public string Summary { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the detail.
        /// </summary>
        /// <value>The detail.</value>
        public string Detail { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the style.
        /// </summary>
        /// <value>The style.</value>
        public string Style { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the click event.
        /// </summary>
        /// <value>This event handler is called when the notification is clicked on.</value>
        public Action<NotificationMessage>? Click { get; set; }
        /// <summary>
        /// Get or set the event for when the notification is closed
        /// </summary>
        public Action<NotificationMessage>? Close { get; set; }
        /// <summary>
        /// Gets or sets click on close action.
        /// </summary>
        /// <value>If true, then the notification will be closed when clicked on.</value>
        public bool CloseOnClick { get; set; }
        /// <summary>
        /// Gets or sets notification payload.
        /// </summary>
        /// <value>Used to store a custom payload that can be retreived later in the click event handler.</value>
        public object? Payload { get; set; }

        /// <summary>
        /// Gets or sets if progress should be shown during duration.
        /// </summary>
        /// <value>If true, then the progress will be shown during duration.</value>
        public bool ShowProgress { get; set; }

        /// <summary>
        /// Gets or sets the detail content.
        /// </summary>
        /// <value>The detail content.</value>
        public RenderFragment<NotificationService>? DetailContent { get; set; }
        /// <summary>
        /// Gets or sets the summary content.
        /// </summary>
        /// <value>The summary content.</value>
        public RenderFragment<NotificationService>? SummaryContent { get; set; }

        /// <summary>
        /// Gets or sets the close button aria-label. When not set a localized default is used.
        /// </summary>
        /// <value>The close button aria-label.</value>
        public string? CloseAriaLabel { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the notification is added to <see cref="NotificationService.History" />.
        /// </summary>
        /// <value><c>true</c> to keep the notification in the history; otherwise, <c>false</c>. Default is <c>true</c>.</value>
        public bool KeepInHistory { get; set; } = true;


        #region Implementation of IEquatable<NotificationMessage> and operators overloading

        /// <summary>
        /// Check if NotificationMessage instance is equal to current instance.
        /// </summary>
        /// <param name="other"></param>
        /// <returns></returns>
        public bool Equals(NotificationMessage? other)
        {
            if(other == null)
            {
                return false;
            }

            if (object.ReferenceEquals(this, other))
            {
                return true;
            }

            return this.Severity == other.Severity
                && this.Summary == other.Summary
                && this.Detail == other.Detail
                && this.Duration == other.Duration
                && this.Style == other.Style
                && this.Click == other.Click
                && this.Close == other.Close
                && this.CloseOnClick == other.CloseOnClick
                && this.Payload == other.Payload
                && this.DetailContent == other.DetailContent
                && this.SummaryContent == other.SummaryContent;
        }

        /// <summary>
        /// Check if object instance is equal to current instance.
        /// </summary>
        /// <param name="obj"></param>
        /// <returns></returns>
        public override bool Equals(object? obj) => Equals(obj as NotificationMessage);

        /// <summary>
        ///  Return a hash code for the current object
        /// </summary>
        /// <returns></returns>
        public override int GetHashCode() => (Summary, Detail, Duration, Style, Click, Close, CloseOnClick, Payload, SummaryContent, DetailContent).GetHashCode();

        /// <summary>
        /// Overloading == operator for NotificationMessage.
        /// </summary>
        /// <param name="message"></param>
        /// <param name="otherMessage"></param>
        /// <returns></returns>
        public static bool operator ==(NotificationMessage? message, NotificationMessage? otherMessage)
        {
            if (message is null)
            {
                if (otherMessage is null)
                {
                    return true;
                }

                return false;
            }

            return message.Equals(otherMessage);
        }

        /// <summary>
        /// Overloading != operator for NotificationMessage.
        /// </summary>
        /// <param name="message"></param>
        /// <param name="otherMessage"></param>
        /// <returns></returns>
        public static bool operator !=(NotificationMessage? message, NotificationMessage? otherMessage)
        {
            return !(message == otherMessage);
        }

        #endregion
    }
}
