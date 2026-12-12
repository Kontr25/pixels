using NUnit.Framework;

namespace StarterKit.Tooltips.Tests
{
    /// <summary>
    /// Проверяет <see cref="TooltipSession"/>: контроль владельца при скрытии, поколение запросов
    /// и полную отмену.
    /// </summary>
    public sealed class TooltipSessionTests
    {
        /// <summary>
        /// Скрытие от старого владельца не отменяет подсказку нового владельца.
        /// </summary>
        [Test]
        public void Session_CancelByOldOwner_DoesNotCloseNewOwner()
        {
            var session = new TooltipSession();
            var firstOwner = new object();
            var secondOwner = new object();

            var firstVersion = session.Begin(new TooltipRequest(firstOwner, "tip_1", null, TooltipPlacement.Auto, null));
            Assert.IsTrue(session.MarkVisible(firstVersion));

            var secondVersion = session.Begin(new TooltipRequest(secondOwner, "tip_2", null, TooltipPlacement.Auto, null));
            Assert.IsFalse(session.MarkVisible(firstVersion));
            Assert.IsTrue(session.MarkVisible(secondVersion));

            Assert.IsFalse(session.TryCancel(firstOwner));
            Assert.IsTrue(session.IsVisible);
            Assert.AreSame(secondOwner, session.ActiveRequest.Owner);

            Assert.IsTrue(session.TryCancel(secondOwner));
            Assert.IsFalse(session.IsVisible);
            Assert.IsNull(session.ActiveRequest);
        }

        /// <summary>
        /// Безусловная отмена сбрасывает запрос и аннулирует его поколение.
        /// </summary>
        [Test]
        public void Session_CancelAll_InvalidatesPendingVersion()
        {
            var session = new TooltipSession();
            var owner = new object();
            var version = session.Begin(new TooltipRequest(owner, "tip_1", null, TooltipPlacement.Auto, null));

            session.CancelAll();

            Assert.IsFalse(session.MarkVisible(version));
            Assert.IsNull(session.ActiveRequest);
        }
    }
}
