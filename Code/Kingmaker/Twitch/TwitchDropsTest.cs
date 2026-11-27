using System.Linq;
using Core.Cheats;
using UnityEngine;

namespace Kingmaker.Twitch;

public class TwitchDropsTest
{
	[Cheat(Name = "twitch_check_linked", Description = "Logs whether the player's Twitch account is linked.", ExecutionPolicy = ExecutionPolicy.PlayMode, Category = "Twitch")]
	public static async void TestLinked()
	{
		Debug.Log($"Player linked status = {await TwitchDropsManager.Instance.GetTwitchLinkedStatus()}");
	}

	[Cheat(Name = "twitch_get_drops", Description = "Fetches and logs the player's available Twitch drop rewards.", ExecutionPolicy = ExecutionPolicy.PlayMode, Category = "Twitch")]
	public static async void TestGetDrops()
	{
		TwitchDropsManager.DropsRewardsResult dropsRewardsResult = await TwitchDropsManager.Instance.GetRewardsAsync();
		string arg = ((dropsRewardsResult.RewardStatus == TwitchDropsClaimStatus.RewardsReceived) ? string.Join(", ", dropsRewardsResult.RewardItems.Select((TwitchDropsManager.DropsRewardsResult.RewardItem it) => $"{it.Item.name} ({it.Count})")) : "N/A");
		Debug.Log($"Rewards status = {dropsRewardsResult.RewardStatus}, items = {arg}");
	}

	[Cheat(Name = "twitch_open_link_page", Description = "Opens the Twitch account-linking page.", ExecutionPolicy = ExecutionPolicy.PlayMode, Category = "Twitch")]
	public static void TestOpenLinkpage()
	{
		TwitchDropsManager.Instance.OpenTwitchLinkPage();
	}

	[Cheat(Name = "twitch_set_fake_uid", Description = "Overrides the game UID sent to Twitch drops (testing).", ExecutionPolicy = ExecutionPolicy.PlayMode, Category = "Twitch")]
	public static void SetFakeGameUid(string fakeUid = null)
	{
		Debug.Log("Setting Fake GameUid to " + fakeUid);
		TwitchDropsManager.Instance.GameUid = fakeUid;
	}
}
