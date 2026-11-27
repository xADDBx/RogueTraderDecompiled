using Kingmaker.Blueprints;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Owlcat.Runtime.Core.Utility.EditorAttributes;

namespace Kingmaker.Console.PS5;

[TypeId("cde3914a915508748812b96948f7a11d")]
public class BlueprintPSStoreRegions : BlueprintScriptableObject
{
	[InfoBox("Двухбуквенные коды стран (ISO 3166-1), чьи пользователи должны владеть SIEA версией игры. Список должен совпадать с Pricing and Availability (PAR) в Content Pipeline. Все остальные страны считается, что относятся к SIEE.")]
	public string[] SieaCountries;
}
