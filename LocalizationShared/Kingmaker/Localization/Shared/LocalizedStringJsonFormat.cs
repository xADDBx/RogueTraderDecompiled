using System.Collections.Generic;
using System.Globalization;
using System.IO;
using JetBrains.Annotations;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Kingmaker.Localization.Shared;

public static class LocalizedStringJsonFormat
{
	private const string KeyField = "key";

	private const string LanguagesField = "languages";

	private const string MetaField = "languages_meta";

	private const string LocaleField = "locale";

	private const string TextField = "text";

	[NotNull]
	public static string Serialize([NotNull] LocalizedStringData data, [NotNull] JsonSerializerSettings settings)
	{
		JObject jObject = JObject.FromObject(data, JsonSerializer.Create(settings));
		JToken value = jObject["key"];
		jObject.Remove("key");
		JArray jArray = new JArray();
		foreach (JObject item in (JArray)jObject["languages"])
		{
			jArray.Add(new JObject
			{
				["locale"] = item["locale"],
				["text"] = item["text"]
			});
			item.Remove("text");
		}
		JObject jObject3 = new JObject
		{
			["key"] = value,
			["languages"] = jArray,
			["languages_meta"] = jObject
		};
		using StringWriter stringWriter = new StringWriter(CultureInfo.InvariantCulture);
		using (JsonTextWriter writer = new JsonTextWriter(stringWriter)
		{
			Formatting = settings.Formatting
		})
		{
			jObject3.WriteTo(writer);
		}
		return stringWriter.ToString();
	}

	[NotNull]
	public static LocalizedStringData Deserialize([NotNull] string json, [NotNull] JsonSerializerSettings settings, out bool isLegacyFormat)
	{
		JObject jObject;
		using (JsonTextReader reader = new JsonTextReader(new StringReader(json))
		{
			DateParseHandling = DateParseHandling.None
		})
		{
			jObject = JObject.Load(reader);
		}
		JsonSerializer jsonSerializer = JsonSerializer.Create(settings);
		if (!(jObject["languages_meta"] is JObject jObject2))
		{
			isLegacyFormat = true;
			return jObject.ToObject<LocalizedStringData>(jsonSerializer);
		}
		isLegacyFormat = false;
		Dictionary<string, Queue<JObject>> dictionary = new Dictionary<string, Queue<JObject>>();
		if (jObject2["languages"] is JArray jArray)
		{
			foreach (JObject item in jArray)
			{
				string key = ((string?)item["locale"]) ?? "";
				if (!dictionary.TryGetValue(key, out var value))
				{
					value = (dictionary[key] = new Queue<JObject>());
				}
				value.Enqueue(item);
			}
		}
		JArray jArray2 = new JArray();
		foreach (JObject item2 in ((JArray)jObject["languages"]) ?? new JArray())
		{
			string key2 = ((string?)item2["locale"]) ?? "";
			Queue<JObject> value2;
			JObject jObject5 = ((dictionary.TryGetValue(key2, out value2) && value2.Count > 0) ? value2.Dequeue() : new JObject { ["locale"] = item2["locale"] });
			jObject5["text"] = item2["text"];
			jArray2.Add(jObject5);
		}
		jObject2["key"] = jObject["key"];
		jObject2["languages"] = jArray2;
		return jObject2.ToObject<LocalizedStringData>(jsonSerializer);
	}
}
