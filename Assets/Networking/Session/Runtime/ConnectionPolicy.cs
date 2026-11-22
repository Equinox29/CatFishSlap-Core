using System.Net;
using System.Net.Sockets;

namespace CatFishSlap.Phase1
{
    public static class ConnectionPolicy
    {
        public const int MaxPlayers = 2;
        public const ushort Port = 7777;

        public static bool HasRoom(int connected, int reserved)
        {
            return connected >= 0 && reserved >= 0 && connected + reserved < MaxPlayers;
        }

        public static bool TryGetIPv4Address(string input, out string address)
        {
            address = null;
            var value = input?.Trim();
            if (string.Equals(value, "localhost", System.StringComparison.OrdinalIgnoreCase))
            {
                address = IPAddress.Loopback.ToString();
                return true;
            }

            if (!IPAddress.TryParse(value, out var parsed) || parsed.AddressFamily != AddressFamily.InterNetwork)
            {
                return false;
            }

            address = parsed.ToString();
            return true;
        }
    }
}
