using NUnit.Framework;

namespace CatFishSlap.Phase1.Tests
{
    public sealed class ConnectionPolicyTests
    {
        [TestCase(0, 0, true)]
        [TestCase(1, 0, true)]
        [TestCase(1, 1, false)]
        [TestCase(2, 0, false)]
        public void AdmissionAccountsForConnectedAndReservedSlots(int connected, int reserved, bool expected)
        {
            Assert.AreEqual(expected, ConnectionPolicy.HasRoom(connected, reserved));
        }

        [Test]
        public void LocalhostMapsToLoopback()
        {
            Assert.IsTrue(ConnectionPolicy.TryGetIPv4Address(" localhost ", out var address));
            Assert.AreEqual("127.0.0.1", address);
        }

        [TestCase("192.168.1.20", true)]
        [TestCase("not-an-address", false)]
        [TestCase("::1", false)]
        public void OnlyIPv4OrLocalhostIsAccepted(string input, bool expected)
        {
            Assert.AreEqual(expected, ConnectionPolicy.TryGetIPv4Address(input, out _));
        }
    }
}
