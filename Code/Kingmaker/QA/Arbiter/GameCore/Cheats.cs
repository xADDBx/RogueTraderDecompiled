using Core.Cheats;
using Kingmaker.QA.Arbiter.Service;
using Owlcat.Runtime.Visual.Effects.WeatherSystem;

namespace Kingmaker.QA.Arbiter.GameCore;

public class Cheats
{
	[Cheat(Name = "arbiter_spt", ExecutionPolicy = ExecutionPolicy.PlayMode, Category = "Arbiter", Description = "Run Arbiter Static Performance Test. <step> - jump interval for camera ([10]), <type> type of algorithm ([0],1,2), <vsync> - ([-1]/0/1)")]
	public static void ArbiterRunStaticPerformanceTest(float step = 10f, int type = 0, int iVSync = -1)
	{
		bool? flag = ((iVSync == -1) ? null : new bool?(iVSync != 0));
		ArbiterService.Initialize<GameCoreArbiterConfigurationProvider>();
		ArbiterService.RunInstruction("StaticPerformanceTest", new object[3] { step, type, flag });
	}

	[Cheat(Name = "weather_set", Description = "Sets the current weather type (default Clear).", Category = "Arbiter")]
	public static InclemencyType SetWeather(InclemencyType type = InclemencyType.Clear)
	{
		return ArbiterIntegration.SetWeather(type);
	}

	[Cheat(Name = "clouds_disable", Description = "Disables volumetric clouds rendering.", Category = "Arbiter")]
	public static void DisableClouds()
	{
		ArbiterIntegration.DisableClouds();
	}

	[Cheat(Name = "clouds_enable", Description = "Enables volumetric clouds rendering.", Category = "Arbiter")]
	public static void EnableClouds()
	{
		ArbiterIntegration.EnableClouds();
	}

	[Cheat(Name = "fog_disable", Description = "Disables volumetric fog.", Category = "Arbiter")]
	public static void DisableFog(bool disable = true)
	{
		ArbiterIntegration.DisableFog(disable);
	}

	[Cheat(Name = "fog_enable", Description = "Enables volumetric fog.", Category = "Arbiter")]
	public static void EnableFog(bool disable = true)
	{
		ArbiterIntegration.EnableFog(disable);
	}

	[Cheat(Name = "wind_disable", Description = "Disables wind.", Category = "Arbiter")]
	public static void DisableWind(bool disable = true)
	{
		ArbiterIntegration.DisableWind();
	}

	[Cheat(Name = "wind_enable", Description = "Enables wind.", Category = "Arbiter")]
	public static void EnableWind()
	{
		ArbiterIntegration.EnableWind();
	}

	[Cheat(Name = "fow_disable", Description = "Disables the fog of war.", Category = "Arbiter")]
	public static void DisableFow()
	{
		ArbiterIntegration.DisableFow();
	}

	[Cheat(Name = "fow_enable", Description = "Enables the fog of war.", Category = "Arbiter")]
	public static void EnableFow()
	{
		ArbiterIntegration.EnableFow();
	}

	[Cheat(Name = "fx_disable", Description = "Disables particle/visual effects.", Category = "Arbiter")]
	public static void DisableFx()
	{
		ArbiterIntegration.DisableFx();
	}

	[Cheat(Name = "fx_enable", Description = "Enables particle/visual effects.", Category = "Arbiter")]
	public static void EnableFx()
	{
		ArbiterIntegration.EnableFx();
	}

	[Cheat(Name = "units_hide", Description = "Hides all unit views.", Category = "Arbiter")]
	public static void HideUnits()
	{
		ArbiterIntegration.HideUnits();
	}

	[Cheat(Name = "units_show", Description = "Shows all unit views.", Category = "Arbiter")]
	public static void ShowUnits()
	{
		ArbiterIntegration.ShowUnits();
	}

	[Cheat(Name = "ui_hide", Description = "Hides the game UI.", Category = "Arbiter")]
	public static void HideUi()
	{
		ArbiterIntegration.HideUi();
	}

	[Cheat(Name = "ui_show", Description = "Shows the game UI.", Category = "Arbiter")]
	public static void ShowUi()
	{
		ArbiterIntegration.ShowUi();
	}
}
