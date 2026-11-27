using UnityEngine;

namespace Kingmaker.Utility;

[HelpURL("https://confluence.owlcat.games/spaces/WH40K/pages/228986555/Вырезание+GameObject+ов+из+билдов")]
public class RemoveOnBuild : MonoBehaviour
{
	public bool RemoveChildrenRecursively = true;

	public bool RemoveOnlyInactiveObjects = true;

	[Tooltip("Если галочка стоит - объект будет удален только с билдов на указанных ниже платформах. Иначе по умолчанию объект удаляется на всех платформах.")]
	public bool FilterByPlatform;

	[Tooltip("Объект (и его дети) будет удален с билдов на указанных платформах, если стоит галочка FilterByPlatform")]
	public BuildPlatformFlags Platforms = BuildPlatformFlags.All;
}
