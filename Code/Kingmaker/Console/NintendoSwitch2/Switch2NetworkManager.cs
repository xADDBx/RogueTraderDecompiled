using System.Threading;
using System.Threading.Tasks;
using Core.Cheats;

namespace Kingmaker.Console.NintendoSwitch2;

public static class Switch2NetworkManager
{
	public enum TokenState
	{
		NoToken,
		HasToken,
		NoNetwork
	}

	public readonly struct Token
	{
		public readonly long Length;

		public readonly byte[] Data;

		public static readonly Token Invalid;

		public Token(long length, byte[] data)
		{
			Length = length;
			Data = data;
		}
	}

	private const int NoNetworkResultModule = 124;

	private const int NoNetworkResultDescription = 59;

	public static async Task EnsureConnectionAsync(CancellationToken token)
	{
	}

	public static bool HasToken()
	{
		return GetTokenState() == TokenState.HasToken;
	}

	public static TokenState GetTokenState()
	{
		return TokenState.NoToken;
	}

	public static async Task<Token> GetNetworkToken()
	{
		return Token.Invalid;
	}

	[Cheat(Name = "get_nsa_token_cheat", Description = "Fetches a Nintendo Switch NSA network token (up to 5 retries) and logs Success.", Category = "Multiplayer")]
	public static async Task<string> GetTokenCheat()
	{
		await GetNetworkToken();
		return "Success";
	}
}
