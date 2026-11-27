using System;

namespace Kingmaker.Utility;

[Flags]
public enum BuildPlatformFlags
{
	None = 0,
	PC = 1,
	Switch2 = 2,
	Xbox = 4,
	PS5 = 8,
	Consoles = 0xE,
	All = -1
}
