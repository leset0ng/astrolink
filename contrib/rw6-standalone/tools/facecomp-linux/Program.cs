using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text;
using System.Text.RegularExpressions;
using MiWatchCompiler.Helpers;
using MiWatchCompiler.Packers;
using XiaomiWatch.Common;
using XiaomiWatch.Common.Action;
using XiaomiWatch.Common.App;
using XiaomiWatch.Common.CheckSum;
using XiaomiWatch.Common.Compress;
using XiaomiWatch.Common.FaceFile;

namespace MiWatchCompiler
{
	internal class AdbBridge
	{
		private const int OffsetFaceId = 40;

		private static string adbFile;

		private static int faceInitId = 362700001;

		private static int faceCurrId = 0;

		private const string watchface_item_new = "{\"id\":\t\"[#####]\",\r\n\"name\":\t\"Storage\",\r\n\"name_translation\":\t[],\r\n\"version\":\t\"0\",\r\n\"type\":\t\"1\",\r\n\"in_use\":\t\"0\",\r\n\"is_delete\":\t\"0\",\r\n\"editable\":\t\"0\",\r\n\"support_album\":\t\"0\",\r\n\"support_AOD\":\t\"0\",\r\n\"support_dark_mode\":\t\"0\",\r\n\"sku\":\t\"0\",\r\n\"power_consumption\":\t\"0\",\r\n\"theme_count\":\t\"1\",\r\n\"color_table\":\t[],\r\n\"color_group_table\":\t[],\r\n\"trial_period\":\t\"0\",\r\n\"theme_type_info\":\t[{\r\n\t\t\"name\":\t\"\",\r\n\t\t\"type\":\t\"0\"\r\n\t}]},\r\n";

		private const string watchfaces_clean_json = "\r\n{\r\n\t\"update_info\":\t{\r\n\t\t\"firmware_version\":\t\"0.0.1\",\r\n\t\t\"update_complete\":\t\"1\"\r\n\t},\r\n\t\"watchface_list\":\t[{\r\n\t\t\t\"id\":\t\"362120001\",\r\n\t\t\t\"name\":\t\"\",\r\n\t\t\t\"name_translation\":\t[{\r\n\t\t\t\t\t\"language\":\t\"0\",\r\n\t\t\t\t\t\"translation\":\t\"Metallurgy\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"language\":\t\"1\",\r\n\t\t\t\t\t\"translation\":\t\"交织\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"language\":\t\"28\",\r\n\t\t\t\t\t\"translation\":\t\"交織\"\r\n\t\t\t\t}],\r\n\t\t\t\"version\":\t\"8\",\r\n\t\t\t\"type\":\t\"0\",\r\n\t\t\t\"in_use\":\t\"0\",\r\n\t\t\t\"is_delete\":\t\"0\",\r\n\t\t\t\"editable\":\t\"1\",\r\n\t\t\t\"support_album\":\t\"0\",\r\n\t\t\t\"support_AOD\":\t\"1\",\r\n\t\t\t\"support_dark_mode\":\t\"0\",\r\n\t\t\t\"sku\":\t\"0\",\r\n\t\t\t\"power_consumption\":\t\"0\",\r\n\t\t\t\"theme_count\":\t\"6\",\r\n\t\t\t\"color_table\":\t[],\r\n\t\t\t\"color_group_table\":\t[],\r\n\t\t\t\"trial_period\":\t\"0\",\r\n\t\t\t\"theme_type_info\":\t[{\r\n\t\t\t\t\t\"name\":\t\"watchface_theme1\",\r\n\t\t\t\t\t\"type\":\t\"0\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"watchface_theme1\",\r\n\t\t\t\t\t\"type\":\t\"1\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"watchface_theme2\",\r\n\t\t\t\t\t\"type\":\t\"0\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"watchface_theme2\",\r\n\t\t\t\t\t\"type\":\t\"1\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"watchface_theme3\",\r\n\t\t\t\t\t\"type\":\t\"0\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"watchface_theme3\",\r\n\t\t\t\t\t\"type\":\t\"1\"\r\n\t\t\t\t}]\r\n\t\t}, {\r\n\t\t\t\"id\":\t\"362120002\",\r\n\t\t\t\"name\":\t\"Dilemma\",\r\n\t\t\t\"name_translation\":\t[],\r\n\t\t\t\"version\":\t\"9\",\r\n\t\t\t\"type\":\t\"0\",\r\n\t\t\t\"in_use\":\t\"0\",\r\n\t\t\t\"is_delete\":\t\"1\",\r\n\t\t\t\"editable\":\t\"1\",\r\n\t\t\t\"support_album\":\t\"0\",\r\n\t\t\t\"support_AOD\":\t\"1\",\r\n\t\t\t\"support_dark_mode\":\t\"0\",\r\n\t\t\t\"sku\":\t\"0\",\r\n\t\t\t\"power_consumption\":\t\"0\",\r\n\t\t\t\"theme_count\":\t\"12\",\r\n\t\t\t\"color_table\":\t[],\r\n\t\t\t\"color_group_table\":\t[],\r\n\t\t\t\"trial_period\":\t\"0\",\r\n\t\t\t\"theme_type_info\":\t[{\r\n\t\t\t\t\t\"name\":\t\"watchface_theme1\",\r\n\t\t\t\t\t\"type\":\t\"0\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"watchface_theme1\",\r\n\t\t\t\t\t\"type\":\t\"1\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"watchface_theme2\",\r\n\t\t\t\t\t\"type\":\t\"0\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"watchface_theme2\",\r\n\t\t\t\t\t\"type\":\t\"1\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"watchface_theme3\",\r\n\t\t\t\t\t\"type\":\t\"0\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"watchface_theme3\",\r\n\t\t\t\t\t\"type\":\t\"1\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"watchface_theme4\",\r\n\t\t\t\t\t\"type\":\t\"0\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"watchface_theme4\",\r\n\t\t\t\t\t\"type\":\t\"1\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"watchface_theme5\",\r\n\t\t\t\t\t\"type\":\t\"0\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"watchface_theme5\",\r\n\t\t\t\t\t\"type\":\t\"1\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"watchface_theme6\",\r\n\t\t\t\t\t\"type\":\t\"0\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"watchface_theme6\",\r\n\t\t\t\t\t\"type\":\t\"1\"\r\n\t\t\t\t}]\r\n\t\t}, {\r\n\t\t\t\"id\":\t\"362120003\",\r\n\t\t\t\"name\":\t\"\",\r\n\t\t\t\"name_translation\":\t[{\r\n\t\t\t\t\t\"language\":\t\"0\",\r\n\t\t\t\t\t\"translation\":\t\"Around town\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"language\":\t\"1\",\r\n\t\t\t\t\t\"translation\":\t\"菱形时间\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"language\":\t\"28\",\r\n\t\t\t\t\t\"translation\":\t\"菱形時間\"\r\n\t\t\t\t}],\r\n\t\t\t\"version\":\t\"259\",\r\n\t\t\t\"type\":\t\"0\",\r\n\t\t\t\"in_use\":\t\"0\",\r\n\t\t\t\"is_delete\":\t\"1\",\r\n\t\t\t\"editable\":\t\"1\",\r\n\t\t\t\"support_album\":\t\"0\",\r\n\t\t\t\"support_AOD\":\t\"1\",\r\n\t\t\t\"support_dark_mode\":\t\"0\",\r\n\t\t\t\"sku\":\t\"0\",\r\n\t\t\t\"power_consumption\":\t\"0\",\r\n\t\t\t\"theme_count\":\t\"4\",\r\n\t\t\t\"color_table\":\t[],\r\n\t\t\t\"color_group_table\":\t[],\r\n\t\t\t\"trial_period\":\t\"0\",\r\n\t\t\t\"theme_type_info\":\t[{\r\n\t\t\t\t\t\"name\":\t\"watchface_theme1\",\r\n\t\t\t\t\t\"type\":\t\"0\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"watchface_theme1\",\r\n\t\t\t\t\t\"type\":\t\"1\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"watchface_theme2\",\r\n\t\t\t\t\t\"type\":\t\"0\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"watchface_theme2\",\r\n\t\t\t\t\t\"type\":\t\"1\"\r\n\t\t\t\t}]\r\n\t\t}, {\r\n\t\t\t\"id\":\t\"362120011\",\r\n\t\t\t\"name\":\t\"\",\r\n\t\t\t\"name_translation\":\t[{\r\n\t\t\t\t\t\"language\":\t\"0\",\r\n\t\t\t\t\t\"translation\":\t\"Black X\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"language\":\t\"1\",\r\n\t\t\t\t\t\"translation\":\t\"Black X\"\r\n\t\t\t\t}],\r\n\t\t\t\"version\":\t\"256\",\r\n\t\t\t\"type\":\t\"0\",\r\n\t\t\t\"in_use\":\t\"0\",\r\n\t\t\t\"is_delete\":\t\"1\",\r\n\t\t\t\"editable\":\t\"1\",\r\n\t\t\t\"support_album\":\t\"0\",\r\n\t\t\t\"support_AOD\":\t\"1\",\r\n\t\t\t\"support_dark_mode\":\t\"0\",\r\n\t\t\t\"sku\":\t\"0\",\r\n\t\t\t\"power_consumption\":\t\"0\",\r\n\t\t\t\"theme_count\":\t\"8\",\r\n\t\t\t\"color_table\":\t[],\r\n\t\t\t\"color_group_table\":\t[],\r\n\t\t\t\"trial_period\":\t\"0\",\r\n\t\t\t\"theme_type_info\":\t[{\r\n\t\t\t\t\t\"name\":\t\"watchface_theme1\",\r\n\t\t\t\t\t\"type\":\t\"0\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"watchface_theme1\",\r\n\t\t\t\t\t\"type\":\t\"1\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"watchface_theme2\",\r\n\t\t\t\t\t\"type\":\t\"0\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"watchface_theme2\",\r\n\t\t\t\t\t\"type\":\t\"1\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"watchface_theme3\",\r\n\t\t\t\t\t\"type\":\t\"0\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"watchface_theme3\",\r\n\t\t\t\t\t\"type\":\t\"1\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"watchface_theme4\",\r\n\t\t\t\t\t\"type\":\t\"0\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"watchface_theme4\",\r\n\t\t\t\t\t\"type\":\t\"1\"\r\n\t\t\t\t}]\r\n\t\t}, {\r\n\t\t\t\"id\":\t\"362130001\",\r\n\t\t\t\"name\":\t\"\",\r\n\t\t\t\"name_translation\":\t[{\r\n\t\t\t\t\t\"language\":\t\"0\",\r\n\t\t\t\t\t\"translation\":\t\"Wonder\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"language\":\t\"1\",\r\n\t\t\t\t\t\"translation\":\t\"Wonder\"\r\n\t\t\t\t}],\r\n\t\t\t\"version\":\t\"10\",\r\n\t\t\t\"type\":\t\"0\",\r\n\t\t\t\"in_use\":\t\"0\",\r\n\t\t\t\"is_delete\":\t\"1\",\r\n\t\t\t\"editable\":\t\"1\",\r\n\t\t\t\"support_album\":\t\"0\",\r\n\t\t\t\"support_AOD\":\t\"1\",\r\n\t\t\t\"support_dark_mode\":\t\"0\",\r\n\t\t\t\"sku\":\t\"0\",\r\n\t\t\t\"power_consumption\":\t\"0\",\r\n\t\t\t\"theme_count\":\t\"8\",\r\n\t\t\t\"color_table\":\t[],\r\n\t\t\t\"color_group_table\":\t[],\r\n\t\t\t\"trial_period\":\t\"0\",\r\n\t\t\t\"theme_type_info\":\t[{\r\n\t\t\t\t\t\"name\":\t\"theme1\",\r\n\t\t\t\t\t\"type\":\t\"0\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"theme1\",\r\n\t\t\t\t\t\"type\":\t\"1\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"theme2\",\r\n\t\t\t\t\t\"type\":\t\"0\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"theme2\",\r\n\t\t\t\t\t\"type\":\t\"1\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"theme3\",\r\n\t\t\t\t\t\"type\":\t\"1\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"theme4\",\r\n\t\t\t\t\t\"type\":\t\"1\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"theme3\",\r\n\t\t\t\t\t\"type\":\t\"0\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"theme4\",\r\n\t\t\t\t\t\"type\":\t\"0\"\r\n\t\t\t\t}]\r\n\t\t}, {\r\n\t\t\t\"id\":\t\"362130002\",\r\n\t\t\t\"name\":\t\"\",\r\n\t\t\t\"name_translation\":\t[{\r\n\t\t\t\t\t\"language\":\t\"0\",\r\n\t\t\t\t\t\"translation\":\t\"Solitude\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"language\":\t\"1\",\r\n\t\t\t\t\t\"translation\":\t\"Noisy 01\"\r\n\t\t\t\t}],\r\n\t\t\t\"version\":\t\"10\",\r\n\t\t\t\"type\":\t\"0\",\r\n\t\t\t\"in_use\":\t\"0\",\r\n\t\t\t\"is_delete\":\t\"1\",\r\n\t\t\t\"editable\":\t\"1\",\r\n\t\t\t\"support_album\":\t\"0\",\r\n\t\t\t\"support_AOD\":\t\"1\",\r\n\t\t\t\"support_dark_mode\":\t\"0\",\r\n\t\t\t\"sku\":\t\"0\",\r\n\t\t\t\"power_consumption\":\t\"0\",\r\n\t\t\t\"theme_count\":\t\"8\",\r\n\t\t\t\"color_table\":\t[],\r\n\t\t\t\"color_group_table\":\t[\"0\", \"15750656\", \"16742446\", \"0\", \"16691520\", \"3430805\", \"1942371\"],\r\n\t\t\t\"trial_period\":\t\"0\",\r\n\t\t\t\"theme_type_info\":\t[{\r\n\t\t\t\t\t\"name\":\t\"theme1\",\r\n\t\t\t\t\t\"type\":\t\"0\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"theme1\",\r\n\t\t\t\t\t\"type\":\t\"1\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"theme2\",\r\n\t\t\t\t\t\"type\":\t\"0\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"theme2\",\r\n\t\t\t\t\t\"type\":\t\"1\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"theme3\",\r\n\t\t\t\t\t\"type\":\t\"1\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"theme4\",\r\n\t\t\t\t\t\"type\":\t\"1\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"theme3\",\r\n\t\t\t\t\t\"type\":\t\"0\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"theme4\",\r\n\t\t\t\t\t\"type\":\t\"0\"\r\n\t\t\t\t}]\r\n\t\t}, {\r\n\t\t\t\"id\":\t\"362130003\",\r\n\t\t\t\"name\":\t\"\",\r\n\t\t\t\"name_translation\":\t[{\r\n\t\t\t\t\t\"language\":\t\"0\",\r\n\t\t\t\t\t\"translation\":\t\"Neat\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"language\":\t\"1\",\r\n\t\t\t\t\t\"translation\":\t\"Neat 01\"\r\n\t\t\t\t}],\r\n\t\t\t\"version\":\t\"10\",\r\n\t\t\t\"type\":\t\"0\",\r\n\t\t\t\"in_use\":\t\"1\",\r\n\t\t\t\"is_delete\":\t\"0\",\r\n\t\t\t\"editable\":\t\"1\",\r\n\t\t\t\"support_album\":\t\"0\",\r\n\t\t\t\"support_AOD\":\t\"1\",\r\n\t\t\t\"support_dark_mode\":\t\"0\",\r\n\t\t\t\"sku\":\t\"0\",\r\n\t\t\t\"power_consumption\":\t\"0\",\r\n\t\t\t\"theme_count\":\t\"14\",\r\n\t\t\t\"color_table\":\t[],\r\n\t\t\t\"color_group_table\":\t[],\r\n\t\t\t\"trial_period\":\t\"0\",\r\n\t\t\t\"theme_type_info\":\t[{\r\n\t\t\t\t\t\"name\":\t\"theme1\",\r\n\t\t\t\t\t\"type\":\t\"0\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"theme1\",\r\n\t\t\t\t\t\"type\":\t\"1\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"theme2\",\r\n\t\t\t\t\t\"type\":\t\"0\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"theme2\",\r\n\t\t\t\t\t\"type\":\t\"1\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"theme3\",\r\n\t\t\t\t\t\"type\":\t\"1\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"theme4\",\r\n\t\t\t\t\t\"type\":\t\"1\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"theme3\",\r\n\t\t\t\t\t\"type\":\t\"0\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"theme4\",\r\n\t\t\t\t\t\"type\":\t\"0\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"theme5\",\r\n\t\t\t\t\t\"type\":\t\"1\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"theme6\",\r\n\t\t\t\t\t\"type\":\t\"1\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"theme7\",\r\n\t\t\t\t\t\"type\":\t\"1\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"theme5\",\r\n\t\t\t\t\t\"type\":\t\"0\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"theme6\",\r\n\t\t\t\t\t\"type\":\t\"0\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"theme7\",\r\n\t\t\t\t\t\"type\":\t\"0\"\r\n\t\t\t\t}]\r\n\t\t}, {\r\n\t\t\t\"id\":\t\"362130004\",\r\n\t\t\t\"name\":\t\"\",\r\n\t\t\t\"name_translation\":\t[{\r\n\t\t\t\t\t\"language\":\t\"0\",\r\n\t\t\t\t\t\"translation\":\t\"Day to night\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"language\":\t\"1\",\r\n\t\t\t\t\t\"translation\":\t\"Daynight 01\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"language\":\t\"2\",\r\n\t\t\t\t\t\"translation\":\t\"Daynight 01\"\r\n\t\t\t\t}],\r\n\t\t\t\"version\":\t\"2560\",\r\n\t\t\t\"type\":\t\"0\",\r\n\t\t\t\"in_use\":\t\"0\",\r\n\t\t\t\"is_delete\":\t\"1\",\r\n\t\t\t\"editable\":\t\"1\",\r\n\t\t\t\"support_album\":\t\"0\",\r\n\t\t\t\"support_AOD\":\t\"1\",\r\n\t\t\t\"support_dark_mode\":\t\"0\",\r\n\t\t\t\"sku\":\t\"0\",\r\n\t\t\t\"power_consumption\":\t\"0\",\r\n\t\t\t\"theme_count\":\t\"4\",\r\n\t\t\t\"color_table\":\t[],\r\n\t\t\t\"color_group_table\":\t[\"2618798\", \"16770595\", \"14614478\"],\r\n\t\t\t\"trial_period\":\t\"0\",\r\n\t\t\t\"theme_type_info\":\t[{\r\n\t\t\t\t\t\"name\":\t\"theme1\",\r\n\t\t\t\t\t\"type\":\t\"0\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"theme1\",\r\n\t\t\t\t\t\"type\":\t\"1\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"theme2\",\r\n\t\t\t\t\t\"type\":\t\"0\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"theme2\",\r\n\t\t\t\t\t\"type\":\t\"1\"\r\n\t\t\t\t}]\r\n\t\t}, {\r\n\t\t\t\"id\":\t\"362130005\",\r\n\t\t\t\"name\":\t\"Minerals-GMT\",\r\n\t\t\t\"name_translation\":\t[],\r\n\t\t\t\"version\":\t\"14\",\r\n\t\t\t\"type\":\t\"0\",\r\n\t\t\t\"in_use\":\t\"0\",\r\n\t\t\t\"is_delete\":\t\"1\",\r\n\t\t\t\"editable\":\t\"1\",\r\n\t\t\t\"support_album\":\t\"0\",\r\n\t\t\t\"support_AOD\":\t\"1\",\r\n\t\t\t\"support_dark_mode\":\t\"0\",\r\n\t\t\t\"sku\":\t\"0\",\r\n\t\t\t\"power_consumption\":\t\"0\",\r\n\t\t\t\"theme_count\":\t\"12\",\r\n\t\t\t\"color_table\":\t[],\r\n\t\t\t\"color_group_table\":\t[],\r\n\t\t\t\"trial_period\":\t\"0\",\r\n\t\t\t\"theme_type_info\":\t[{\r\n\t\t\t\t\t\"name\":\t\"theme1\",\r\n\t\t\t\t\t\"type\":\t\"0\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"theme1\",\r\n\t\t\t\t\t\"type\":\t\"1\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"theme2\",\r\n\t\t\t\t\t\"type\":\t\"0\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"theme2\",\r\n\t\t\t\t\t\"type\":\t\"1\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"theme3\",\r\n\t\t\t\t\t\"type\":\t\"1\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"theme4\",\r\n\t\t\t\t\t\"type\":\t\"1\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"theme5\",\r\n\t\t\t\t\t\"type\":\t\"1\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"theme6\",\r\n\t\t\t\t\t\"type\":\t\"1\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"theme3\",\r\n\t\t\t\t\t\"type\":\t\"0\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"theme4\",\r\n\t\t\t\t\t\"type\":\t\"0\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"theme5\",\r\n\t\t\t\t\t\"type\":\t\"0\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"theme6\",\r\n\t\t\t\t\t\"type\":\t\"0\"\r\n\t\t\t\t}]\r\n\t\t}, {\r\n\t\t\t\"id\":\t\"362130006\",\r\n\t\t\t\"name\":\t\"\",\r\n\t\t\t\"name_translation\":\t[{\r\n\t\t\t\t\t\"language\":\t\"0\",\r\n\t\t\t\t\t\"translation\":\t\"Wheel\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"language\":\t\"1\",\r\n\t\t\t\t\t\"translation\":\t\"Wheel\"\r\n\t\t\t\t}],\r\n\t\t\t\"version\":\t\"10\",\r\n\t\t\t\"type\":\t\"0\",\r\n\t\t\t\"in_use\":\t\"0\",\r\n\t\t\t\"is_delete\":\t\"1\",\r\n\t\t\t\"editable\":\t\"1\",\r\n\t\t\t\"support_album\":\t\"0\",\r\n\t\t\t\"support_AOD\":\t\"1\",\r\n\t\t\t\"support_dark_mode\":\t\"0\",\r\n\t\t\t\"sku\":\t\"0\",\r\n\t\t\t\"power_consumption\":\t\"0\",\r\n\t\t\t\"theme_count\":\t\"4\",\r\n\t\t\t\"color_table\":\t[],\r\n\t\t\t\"color_group_table\":\t[\"16728064\", \"65504\", \"10474914\", \"16769688\", \"15819315\", \"65504\", \"10474914\", \"16769688\"],\r\n\t\t\t\"trial_period\":\t\"0\",\r\n\t\t\t\"theme_type_info\":\t[{\r\n\t\t\t\t\t\"name\":\t\"theme1\",\r\n\t\t\t\t\t\"type\":\t\"0\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"theme1\",\r\n\t\t\t\t\t\"type\":\t\"1\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"theme2\",\r\n\t\t\t\t\t\"type\":\t\"0\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"theme2\",\r\n\t\t\t\t\t\"type\":\t\"1\"\r\n\t\t\t\t}]\r\n\t\t}, {\r\n\t\t\t\"id\":\t\"362130007\",\r\n\t\t\t\"name\":\t\"\",\r\n\t\t\t\"name_translation\":\t[{\r\n\t\t\t\t\t\"language\":\t\"0\",\r\n\t\t\t\t\t\"translation\":\t\"Order\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"language\":\t\"1\",\r\n\t\t\t\t\t\"translation\":\t\"Order W\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"language\":\t\"2\",\r\n\t\t\t\t\t\"translation\":\t\"Order W\"\r\n\t\t\t\t}],\r\n\t\t\t\"version\":\t\"1536\",\r\n\t\t\t\"type\":\t\"0\",\r\n\t\t\t\"in_use\":\t\"0\",\r\n\t\t\t\"is_delete\":\t\"1\",\r\n\t\t\t\"editable\":\t\"1\",\r\n\t\t\t\"support_album\":\t\"0\",\r\n\t\t\t\"support_AOD\":\t\"1\",\r\n\t\t\t\"support_dark_mode\":\t\"0\",\r\n\t\t\t\"sku\":\t\"0\",\r\n\t\t\t\"power_consumption\":\t\"0\",\r\n\t\t\t\"theme_count\":\t\"6\",\r\n\t\t\t\"color_table\":\t[],\r\n\t\t\t\"color_group_table\":\t[],\r\n\t\t\t\"trial_period\":\t\"0\",\r\n\t\t\t\"theme_type_info\":\t[{\r\n\t\t\t\t\t\"name\":\t\"theme1\",\r\n\t\t\t\t\t\"type\":\t\"0\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"theme1\",\r\n\t\t\t\t\t\"type\":\t\"1\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"theme2\",\r\n\t\t\t\t\t\"type\":\t\"0\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"theme2\",\r\n\t\t\t\t\t\"type\":\t\"1\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"theme3\",\r\n\t\t\t\t\t\"type\":\t\"1\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"theme3\",\r\n\t\t\t\t\t\"type\":\t\"0\"\r\n\t\t\t\t}]\r\n\t\t}, {\r\n\t\t\t\"id\":\t\"362130008\",\r\n\t\t\t\"name\":\t\"\",\r\n\t\t\t\"name_translation\":\t[{\r\n\t\t\t\t\t\"language\":\t\"0\",\r\n\t\t\t\t\t\"translation\":\t\"Explore\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"language\":\t\"1\",\r\n\t\t\t\t\t\"translation\":\t\"Explore\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"language\":\t\"2\",\r\n\t\t\t\t\t\"translation\":\t\"Explore\"\r\n\t\t\t\t}],\r\n\t\t\t\"version\":\t\"512\",\r\n\t\t\t\"type\":\t\"0\",\r\n\t\t\t\"in_use\":\t\"0\",\r\n\t\t\t\"is_delete\":\t\"1\",\r\n\t\t\t\"editable\":\t\"1\",\r\n\t\t\t\"support_album\":\t\"0\",\r\n\t\t\t\"support_AOD\":\t\"1\",\r\n\t\t\t\"support_dark_mode\":\t\"0\",\r\n\t\t\t\"sku\":\t\"0\",\r\n\t\t\t\"power_consumption\":\t\"0\",\r\n\t\t\t\"theme_count\":\t\"2\",\r\n\t\t\t\"color_table\":\t[],\r\n\t\t\t\"color_group_table\":\t[\"6663423\", \"5947804\"],\r\n\t\t\t\"trial_period\":\t\"0\",\r\n\t\t\t\"theme_type_info\":\t[{\r\n\t\t\t\t\t\"name\":\t\"theme1\",\r\n\t\t\t\t\t\"type\":\t\"0\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"theme1\",\r\n\t\t\t\t\t\"type\":\t\"1\"\r\n\t\t\t\t}]\r\n\t\t}, {\r\n\t\t\t\"id\":\t\"362130009\",\r\n\t\t\t\"name\":\t\"\",\r\n\t\t\t\"name_translation\":\t[{\r\n\t\t\t\t\t\"language\":\t\"0\",\r\n\t\t\t\t\t\"translation\":\t\"Spectrum\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"language\":\t\"1\",\r\n\t\t\t\t\t\"translation\":\t\"Order\"\r\n\t\t\t\t}],\r\n\t\t\t\"version\":\t\"10\",\r\n\t\t\t\"type\":\t\"0\",\r\n\t\t\t\"in_use\":\t\"0\",\r\n\t\t\t\"is_delete\":\t\"1\",\r\n\t\t\t\"editable\":\t\"1\",\r\n\t\t\t\"support_album\":\t\"0\",\r\n\t\t\t\"support_AOD\":\t\"1\",\r\n\t\t\t\"support_dark_mode\":\t\"0\",\r\n\t\t\t\"sku\":\t\"0\",\r\n\t\t\t\"power_consumption\":\t\"0\",\r\n\t\t\t\"theme_count\":\t\"2\",\r\n\t\t\t\"color_table\":\t[],\r\n\t\t\t\"color_group_table\":\t[],\r\n\t\t\t\"trial_period\":\t\"0\",\r\n\t\t\t\"theme_type_info\":\t[{\r\n\t\t\t\t\t\"name\":\t\"theme1\",\r\n\t\t\t\t\t\"type\":\t\"0\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"theme1\",\r\n\t\t\t\t\t\"type\":\t\"1\"\r\n\t\t\t\t}]\r\n\t\t}, {\r\n\t\t\t\"id\":\t\"362130011\",\r\n\t\t\t\"name\":\t\"\",\r\n\t\t\t\"name_translation\":\t[{\r\n\t\t\t\t\t\"language\":\t\"0\",\r\n\t\t\t\t\t\"translation\":\t\"Fortune\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"language\":\t\"1\",\r\n\t\t\t\t\t\"translation\":\t\"Wonder Yellow\"\r\n\t\t\t\t}],\r\n\t\t\t\"version\":\t\"10\",\r\n\t\t\t\"type\":\t\"0\",\r\n\t\t\t\"in_use\":\t\"0\",\r\n\t\t\t\"is_delete\":\t\"1\",\r\n\t\t\t\"editable\":\t\"1\",\r\n\t\t\t\"support_album\":\t\"0\",\r\n\t\t\t\"support_AOD\":\t\"1\",\r\n\t\t\t\"support_dark_mode\":\t\"0\",\r\n\t\t\t\"sku\":\t\"0\",\r\n\t\t\t\"power_consumption\":\t\"0\",\r\n\t\t\t\"theme_count\":\t\"6\",\r\n\t\t\t\"color_table\":\t[],\r\n\t\t\t\"color_group_table\":\t[],\r\n\t\t\t\"trial_period\":\t\"0\",\r\n\t\t\t\"theme_type_info\":\t[{\r\n\t\t\t\t\t\"name\":\t\"theme1\",\r\n\t\t\t\t\t\"type\":\t\"0\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"theme1\",\r\n\t\t\t\t\t\"type\":\t\"1\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"theme2\",\r\n\t\t\t\t\t\"type\":\t\"0\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"theme2\",\r\n\t\t\t\t\t\"type\":\t\"1\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"theme3\",\r\n\t\t\t\t\t\"type\":\t\"1\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"theme3\",\r\n\t\t\t\t\t\"type\":\t\"0\"\r\n\t\t\t\t}]\r\n\t\t}, {\r\n\t\t\t\"id\":\t\"362130012\",\r\n\t\t\t\"name\":\t\"\",\r\n\t\t\t\"name_translation\":\t[{\r\n\t\t\t\t\t\"language\":\t\"0\",\r\n\t\t\t\t\t\"translation\":\t\"Spotlight\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"language\":\t\"1\",\r\n\t\t\t\t\t\"translation\":\t\"Spotlight\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"language\":\t\"2\",\r\n\t\t\t\t\t\"translation\":\t\"Spotlight\"\r\n\t\t\t\t}],\r\n\t\t\t\"version\":\t\"2304\",\r\n\t\t\t\"type\":\t\"0\",\r\n\t\t\t\"in_use\":\t\"0\",\r\n\t\t\t\"is_delete\":\t\"1\",\r\n\t\t\t\"editable\":\t\"1\",\r\n\t\t\t\"support_album\":\t\"0\",\r\n\t\t\t\"support_AOD\":\t\"1\",\r\n\t\t\t\"support_dark_mode\":\t\"0\",\r\n\t\t\t\"sku\":\t\"0\",\r\n\t\t\t\"power_consumption\":\t\"0\",\r\n\t\t\t\"theme_count\":\t\"6\",\r\n\t\t\t\"color_table\":\t[],\r\n\t\t\t\"color_group_table\":\t[\"3708652\", \"15493432\", \"6061409\", \"11776947\", \"6396363\", \"8040322\"],\r\n\t\t\t\"trial_period\":\t\"0\",\r\n\t\t\t\"theme_type_info\":\t[{\r\n\t\t\t\t\t\"name\":\t\"theme1\",\r\n\t\t\t\t\t\"type\":\t\"0\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"theme1\",\r\n\t\t\t\t\t\"type\":\t\"1\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"theme2\",\r\n\t\t\t\t\t\"type\":\t\"0\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"theme2\",\r\n\t\t\t\t\t\"type\":\t\"1\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"theme3\",\r\n\t\t\t\t\t\"type\":\t\"1\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"theme3\",\r\n\t\t\t\t\t\"type\":\t\"0\"\r\n\t\t\t\t}]\r\n\t\t}, {\r\n\t\t\t\"id\":\t\"362130015\",\r\n\t\t\t\"name\":\t\"\",\r\n\t\t\t\"name_translation\":\t[{\r\n\t\t\t\t\t\"language\":\t\"0\",\r\n\t\t\t\t\t\"translation\":\t\"Neat Pro\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"language\":\t\"1\",\r\n\t\t\t\t\t\"translation\":\t\"Neat Pro\"\r\n\t\t\t\t}],\r\n\t\t\t\"version\":\t\"10\",\r\n\t\t\t\"type\":\t\"0\",\r\n\t\t\t\"in_use\":\t\"0\",\r\n\t\t\t\"is_delete\":\t\"1\",\r\n\t\t\t\"editable\":\t\"1\",\r\n\t\t\t\"support_album\":\t\"0\",\r\n\t\t\t\"support_AOD\":\t\"1\",\r\n\t\t\t\"support_dark_mode\":\t\"0\",\r\n\t\t\t\"sku\":\t\"0\",\r\n\t\t\t\"power_consumption\":\t\"0\",\r\n\t\t\t\"theme_count\":\t\"14\",\r\n\t\t\t\"color_table\":\t[],\r\n\t\t\t\"color_group_table\":\t[],\r\n\t\t\t\"trial_period\":\t\"0\",\r\n\t\t\t\"theme_type_info\":\t[{\r\n\t\t\t\t\t\"name\":\t\"theme1\",\r\n\t\t\t\t\t\"type\":\t\"0\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"theme1\",\r\n\t\t\t\t\t\"type\":\t\"1\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"theme2\",\r\n\t\t\t\t\t\"type\":\t\"0\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"theme2\",\r\n\t\t\t\t\t\"type\":\t\"1\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"theme3\",\r\n\t\t\t\t\t\"type\":\t\"1\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"theme4\",\r\n\t\t\t\t\t\"type\":\t\"1\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"theme5\",\r\n\t\t\t\t\t\"type\":\t\"1\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"theme6\",\r\n\t\t\t\t\t\"type\":\t\"1\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"theme7\",\r\n\t\t\t\t\t\"type\":\t\"1\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"theme3\",\r\n\t\t\t\t\t\"type\":\t\"0\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"theme4\",\r\n\t\t\t\t\t\"type\":\t\"0\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"theme5\",\r\n\t\t\t\t\t\"type\":\t\"0\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"theme6\",\r\n\t\t\t\t\t\"type\":\t\"0\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"theme7\",\r\n\t\t\t\t\t\"type\":\t\"0\"\r\n\t\t\t\t}]\r\n\t\t}, [#####]{\r\n\t\t\t\"id\":\t\"362150001\",\r\n\t\t\t\"name\":\t\"362150001_默认息屏1\",\r\n\t\t\t\"name_translation\":\t[],\r\n\t\t\t\"version\":\t\"257\",\r\n\t\t\t\"type\":\t\"2\",\r\n\t\t\t\"in_use\":\t\"1\",\r\n\t\t\t\"is_delete\":\t\"0\",\r\n\t\t\t\"editable\":\t\"1\",\r\n\t\t\t\"support_album\":\t\"0\",\r\n\t\t\t\"support_AOD\":\t\"0\",\r\n\t\t\t\"support_dark_mode\":\t\"0\",\r\n\t\t\t\"sku\":\t\"0\",\r\n\t\t\t\"power_consumption\":\t\"0\",\r\n\t\t\t\"theme_count\":\t\"2\",\r\n\t\t\t\"color_table\":\t[],\r\n\t\t\t\"color_group_table\":\t[],\r\n\t\t\t\"trial_period\":\t\"0\",\r\n\t\t\t\"theme_type_info\":\t[{\r\n\t\t\t\t\t\"name\":\t\"theme1\",\r\n\t\t\t\t\t\"type\":\t\"0\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"theme2\",\r\n\t\t\t\t\t\"type\":\t\"0\"\r\n\t\t\t\t}]\r\n\t\t}, {\r\n\t\t\t\"id\":\t\"362150003\",\r\n\t\t\t\"name\":\t\"362150003_默认息屏3\",\r\n\t\t\t\"name_translation\":\t[],\r\n\t\t\t\"version\":\t\"257\",\r\n\t\t\t\"type\":\t\"2\",\r\n\t\t\t\"in_use\":\t\"0\",\r\n\t\t\t\"is_delete\":\t\"0\",\r\n\t\t\t\"editable\":\t\"1\",\r\n\t\t\t\"support_album\":\t\"0\",\r\n\t\t\t\"support_AOD\":\t\"0\",\r\n\t\t\t\"support_dark_mode\":\t\"0\",\r\n\t\t\t\"sku\":\t\"0\",\r\n\t\t\t\"power_consumption\":\t\"0\",\r\n\t\t\t\"theme_count\":\t\"2\",\r\n\t\t\t\"color_table\":\t[],\r\n\t\t\t\"color_group_table\":\t[],\r\n\t\t\t\"trial_period\":\t\"0\",\r\n\t\t\t\"theme_type_info\":\t[{\r\n\t\t\t\t\t\"name\":\t\"theme1\",\r\n\t\t\t\t\t\"type\":\t\"0\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"theme2\",\r\n\t\t\t\t\t\"type\":\t\"0\"\r\n\t\t\t\t}]\r\n\t\t}, {\r\n\t\t\t\"id\":\t\"362150004\",\r\n\t\t\t\"name\":\t\"362150004_默认息屏4\",\r\n\t\t\t\"name_translation\":\t[],\r\n\t\t\t\"version\":\t\"257\",\r\n\t\t\t\"type\":\t\"2\",\r\n\t\t\t\"in_use\":\t\"0\",\r\n\t\t\t\"is_delete\":\t\"0\",\r\n\t\t\t\"editable\":\t\"1\",\r\n\t\t\t\"support_album\":\t\"0\",\r\n\t\t\t\"support_AOD\":\t\"0\",\r\n\t\t\t\"support_dark_mode\":\t\"0\",\r\n\t\t\t\"sku\":\t\"0\",\r\n\t\t\t\"power_consumption\":\t\"0\",\r\n\t\t\t\"theme_count\":\t\"2\",\r\n\t\t\t\"color_table\":\t[],\r\n\t\t\t\"color_group_table\":\t[],\r\n\t\t\t\"trial_period\":\t\"0\",\r\n\t\t\t\"theme_type_info\":\t[{\r\n\t\t\t\t\t\"name\":\t\"theme1\",\r\n\t\t\t\t\t\"type\":\t\"0\"\r\n\t\t\t\t}, {\r\n\t\t\t\t\t\"name\":\t\"theme2\",\r\n\t\t\t\t\t\"type\":\t\"0\"\r\n\t\t\t\t}]\r\n\t\t}, {\r\n\t\t\t\"id\":\t\"362150005\",\r\n\t\t\t\"name\":\t\"362150005_默认息屏5\",\r\n\t\t\t\"name_translation\":\t[],\r\n\t\t\t\"version\":\t\"257\",\r\n\t\t\t\"type\":\t\"2\",\r\n\t\t\t\"in_use\":\t\"0\",\r\n\t\t\t\"is_delete\":\t\"0\",\r\n\t\t\t\"editable\":\t\"0\",\r\n\t\t\t\"support_album\":\t\"0\",\r\n\t\t\t\"support_AOD\":\t\"0\",\r\n\t\t\t\"support_dark_mode\":\t\"0\",\r\n\t\t\t\"sku\":\t\"0\",\r\n\t\t\t\"power_consumption\":\t\"0\",\r\n\t\t\t\"theme_count\":\t\"1\",\r\n\t\t\t\"color_table\":\t[],\r\n\t\t\t\"color_group_table\":\t[],\r\n\t\t\t\"trial_period\":\t\"0\",\r\n\t\t\t\"theme_type_info\":\t[{\r\n\t\t\t\t\t\"name\":\t\"theme1\",\r\n\t\t\t\t\t\"type\":\t\"0\"\r\n\t\t\t\t}]\r\n\t\t}, {\r\n\t\t\t\"id\":\t\"362150006\",\r\n\t\t\t\"name\":\t\"362150006_默认息屏6\",\r\n\t\t\t\"name_translation\":\t[],\r\n\t\t\t\"version\":\t\"1\",\r\n\t\t\t\"type\":\t\"2\",\r\n\t\t\t\"in_use\":\t\"0\",\r\n\t\t\t\"is_delete\":\t\"0\",\r\n\t\t\t\"editable\":\t\"0\",\r\n\t\t\t\"support_album\":\t\"0\",\r\n\t\t\t\"support_AOD\":\t\"0\",\r\n\t\t\t\"support_dark_mode\":\t\"0\",\r\n\t\t\t\"sku\":\t\"0\",\r\n\t\t\t\"power_consumption\":\t\"0\",\r\n\t\t\t\"theme_count\":\t\"1\",\r\n\t\t\t\"color_table\":\t[],\r\n\t\t\t\"color_group_table\":\t[],\r\n\t\t\t\"trial_period\":\t\"0\",\r\n\t\t\t\"theme_type_info\":\t[{\r\n\t\t\t\t\t\"name\":\t\"theme1\",\r\n\t\t\t\t\t\"type\":\t\"0\"\r\n\t\t\t\t}]\r\n\t\t}, {\r\n\t\t\t\"id\":\t\"362150007\",\r\n\t\t\t\"name\":\t\"长续航模式表盘\",\r\n\t\t\t\"name_translation\":\t[],\r\n\t\t\t\"version\":\t\"1\",\r\n\t\t\t\"type\":\t\"2\",\r\n\t\t\t\"in_use\":\t\"0\",\r\n\t\t\t\"is_delete\":\t\"0\",\r\n\t\t\t\"editable\":\t\"0\",\r\n\t\t\t\"support_album\":\t\"0\",\r\n\t\t\t\"support_AOD\":\t\"0\",\r\n\t\t\t\"support_dark_mode\":\t\"0\",\r\n\t\t\t\"sku\":\t\"0\",\r\n\t\t\t\"power_consumption\":\t\"0\",\r\n\t\t\t\"theme_count\":\t\"1\",\r\n\t\t\t\"color_table\":\t[],\r\n\t\t\t\"color_group_table\":\t[],\r\n\t\t\t\"trial_period\":\t\"0\",\r\n\t\t\t\"theme_type_info\":\t[{\r\n\t\t\t\t\t\"name\":\t\"theme1\",\r\n\t\t\t\t\t\"type\":\t\"0\"\r\n\t\t\t\t}]\r\n\t\t}]\r\n}\r\n";

		internal static int Push(string outputFilename)
		{
			string? directoryName = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
			string text = Path.Combine(Path.GetDirectoryName(outputFilename), "resource.bin");
			adbFile = Path.Combine(directoryName, "adb.exe");
			(int, string) tuple = ExecuteAdbCommand("shell ls -l /data/app/watchface/market");
			if (tuple.Item1 != 0)
			{
				return -1;
			}
			bool flag = false;
			if (!string.IsNullOrEmpty(tuple.Item2))
			{
				MatchCollection matchCollection = new Regex("\\d{9}(?=/)").Matches(tuple.Item2);
				if (matchCollection.Count > 0)
				{
					int[] source = (from Match c in matchCollection
						select int.Parse(c.Value) into c
						orderby c
						select c).ToArray();
					int watchfaceId = GetWatchfaceId(text);
					if (source.Contains(watchfaceId))
					{
						faceCurrId = watchfaceId;
						flag = true;
					}
					else
					{
						faceCurrId = source.Last() + 1;
					}
				}
				else
				{
					faceCurrId = faceInitId;
				}
			}
			if (flag)
			{
				DeletePrevInstalledFace();
			}
			if (ExecuteAdbCommand($"shell mkdir /data/app/watchface/market/{faceCurrId}").code != 0)
			{
				return -2;
			}
			SetWatchfaceId(outputFilename, text, faceCurrId);
			if (ExecuteAdbCommand($"push \"{text}\" /data/app/watchface/market/{faceCurrId}/resource.bin").code != 0)
			{
				return -3;
			}
			if (ExecuteAdbCommand("shell rm /data/app/watchface/watchface_list.json").code != 0)
			{
				return -4;
			}
			if (ExecuteAdbCommand("shell reboot").code != 0)
			{
				return -5;
			}
			return 0;
		}

		private static int DeletePrevInstalledFace()
		{
			return DeleteDirectoryFiles($"/data/app/watchface/market/{faceCurrId}");
		}

		private static int DeleteDirectoryFiles(string path)
		{
			(int, string) tuple = ExecuteAdbCommand("shell ls -l " + path);
			if (tuple.Item1 != 0)
			{
				return -1;
			}
			foreach (FileSystemEntry item in ParseDirectoryEntries(tuple.Item2))
			{
				if (item.IsDirectory)
				{
					DeleteDirectoryFiles(path + "/" + item.Name.TrimEnd(new char[1] { '/' }));
				}
				ExecuteAdbCommand("shell rm " + path + "/" + item.Name);
			}
			return 0;
		}

		private static List<FileSystemEntry> ParseDirectoryEntries(string msg)
		{
			Regex regex = new Regex("(?<type>d|-)[rwx-]{9}\\s+\\d+\\s+(?<size>\\d+)\\s+(?<name>.+)$", RegexOptions.Multiline);
			List<FileSystemEntry> list = new List<FileSystemEntry>();
			foreach (Match item in regex.Matches(msg))
			{
				list.Add(new FileSystemEntry
				{
					IsDirectory = (item.Groups["type"].Value == "d"),
					Size = item.Groups["size"].Value,
					Name = item.Groups["name"].Value
				});
			}
			return list;
		}

		private static int GetWatchfaceId(string outputFilename)
		{
			if (!File.Exists(outputFilename))
			{
				return -1;
			}
			if (int.TryParse(BinaryExtender.GetAsciiString(File.ReadAllBytes(outputFilename), 40u), out var result))
			{
				return result;
			}
			return -1;
		}

		private static void SetWatchfaceId(string inFilename, string outFilename, int faceCurrId)
		{
			byte[] array = File.ReadAllBytes(inFilename);
			array[5] = 10;
			BinaryExtender.SetByteArray(array, 40, Encoding.ASCII.GetBytes(faceCurrId.ToString()));
			File.WriteAllBytes(outFilename, array);
		}

		private static (int code, string msg) ExecuteAdbCommand(string command)
		{
			ProcessStartInfo startInfo = new ProcessStartInfo
			{
				FileName = adbFile,
				Arguments = command,
				RedirectStandardOutput = true,
				RedirectStandardError = true,
				UseShellExecute = false,
				CreateNoWindow = true
			};
			try
			{
				using Process process = Process.Start(startInfo);
				string item = process.StandardOutput.ReadToEnd();
				string item2 = process.StandardError.ReadToEnd();
				process.WaitForExit();
				if (process.ExitCode == 0)
				{
					return (0, item);
				}
				return (-1, item2);
			}
			catch (Exception ex)
			{
				Console.WriteLine("Error: " + ex.Message);
				return (-2, ex.Message);
			}
		}
	}
	internal class FileSystemEntry
	{
		public bool IsDirectory { get; set; }

		public string Size { get; set; }

		public string Name { get; set; }
	}
	internal class Compiler
	{
		internal static WatchType Exec(string srcFile, string dstFile)
		{
			//IL_001b: Unknown result type (might be due to invalid IL or missing references)
			//IL_0020: Unknown result type (might be due to invalid IL or missing references)
			//IL_0025: Unknown result type (might be due to invalid IL or missing references)
			//IL_002a: Unknown result type (might be due to invalid IL or missing references)
			//IL_002b: Unknown result type (might be due to invalid IL or missing references)
			if (FaceProject.Deserialize(Namespace.Prepare(File.ReadAllText(srcFile))).DeviceType == 12)
			{
				return RW3ActivePacker.Exec(srcFile, dstFile);
			}
			return DefaultPacker.Exec(srcFile, dstFile);
		}
	}
	internal class FaceElement
	{
		public uint TargetId { get; internal set; }

		public int PosX { get; internal set; }

		public int PosY { get; internal set; }

		public FaceElement()
		{
		}

		public FaceElement(uint targetId, int posX = 0, int posY = 0)
		{
			TargetId = targetId;
			PosX = posX;
			PosY = posY;
		}
	}
	internal class FaceImage
	{
		public uint Id { get; internal set; }

		public string Name { get; internal set; }

		public int Width { get; internal set; }

		public int Height { get; internal set; }
	}
	internal class FaceImageList
	{
		public uint Id { get; internal set; }

		public string[] NameList { get; internal set; }

		public int Width { get; internal set; }

		public int Height { get; internal set; }
	}
	internal class Program
	{
		private const string adbUtilExeName = "adb.exe";

		private const string library = "MiWatchCompiler.Lib.Magick.NET-Q16-AnyCPU.dll";

		public const string libraryCommon = "MiWatchCompiler.Lib.XiaomiWatch.Common.dll";

		private const string info = "<?xml version=\"1.0\" encoding=\"utf-8\" ?><FaceInfo ID=\"1340923058\" Type=\"1\" Size=\"1875887\" DeviceType=\"1\" Title=\"{0}\" DeviceVersion=\"7.1.0\" DeciceTypeName=\"{1}\" />";

		[STAThread]
		private static void Main(string[] args)
		{
			AppDomain.CurrentDomain.AssemblyResolve += AssemblyResolver;
			MainBody(args);
		}

		[MethodImpl(MethodImplOptions.NoInlining)]
		private static void MainBody(string[] args)
		{
			//IL_0093: Unknown result type (might be due to invalid IL or missing references)
			//IL_0098: Unknown result type (might be due to invalid IL or missing references)
			//IL_00a4: Unknown result type (might be due to invalid IL or missing references)
			if (args.Length < 5)
			{
				Console.WriteLine("Error: wrong argument size");
				Console.WriteLine("Usage: Compiler -b {full path to .fprj} output {name of file.face} {id}");
				return;
			}
			AppDomain.CurrentDomain.AssemblyResolve += AssemblyResolver;
			_ = args[0];
			string text = args[1];
			string path = args[2];
			string text2 = args[3];
			int.Parse(args[4]);
			string directoryName = Path.GetDirectoryName(text);
			string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(text2);
			string directoryName2 = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
			bool flag = true;
			Console.WriteLine("Loading " + text);
			string text3 = null;
			string text4 = "Mi Band 7 Pro";
			try
			{
				text3 = Path.Combine(path, text2);
				WatchType val = Compiler.Exec(text, text3);
				text4 = Enum.GetName(typeof(WatchType), val);
				Console.WriteLine("Watch: " + text4);
				Console.WriteLine("Watchface: " + text2 + " is ready");
				Console.WriteLine("------------------------------- No Errors -------------------------------");
				flag = false;
			}
			catch (Exception ex)
			{
				Console.WriteLine("Error: " + ex.Message);
				Console.WriteLine("============ Errors: 1 ============");
			}
			File.WriteAllText(directoryName + "/output/" + fileNameWithoutExtension + ".info", $"<?xml version=\"1.0\" encoding=\"utf-8\" ?><FaceInfo ID=\"1340923058\" Type=\"1\" Size=\"1875887\" DeviceType=\"1\" Title=\"{fileNameWithoutExtension}\" DeviceVersion=\"7.1.0\" DeciceTypeName=\"{text4}\" />");
			if (!flag)
			{
				if (File.Exists(Path.Combine(directoryName2, "adb.exe")))
				{
					Console.WriteLine("Uploading watchface via adb into emulator..");
					AdbBridge.Push(text3);
					Console.WriteLine("Upload is complete");
				}
				else
				{
					Console.WriteLine("adb util is missing, skipping to upload into emulator.");
				}
				Console.WriteLine("-------------------------------------------------------------------------------");
			}
		}

		private static Assembly AssemblyResolver(object sender, ResolveEventArgs args)
		{
			Assembly assembly = null;
			assembly = LoadAssembly(args, "Magick", "MiWatchCompiler.Lib.Magick.NET-Q16-AnyCPU.dll");
			if (assembly != null)
			{
				return assembly;
			}
			assembly = LoadAssembly(args, "XiaomiWatch", "MiWatchCompiler.Lib.XiaomiWatch.Common.dll");
			_ = assembly != null;
			return assembly;
		}

		private static Assembly LoadAssembly(ResolveEventArgs args, string name, string libName)
		{
			Assembly executingAssembly = Assembly.GetExecutingAssembly();
			if (args.Name.Contains(name))
			{
				using (Stream stream = executingAssembly.GetManifestResourceStream(libName))
				{
					using BinaryReader binaryReader = new BinaryReader(stream);
					byte[] array = new byte[stream.Length];
					binaryReader.Read(array, 0, array.Length);
					return Assembly.Load(array);
				}
			}
			return null;
		}
	}
}
namespace MiWatchCompiler.Packers
{
	internal class DefaultPacker
	{
		private static byte[] header = new byte[168]
		{
			90, 165, 52, 18, 0, 0, 0, 0, 0, 0,
			0, 0, 0, 0, 0, 0, 1, 7, 0, 0,
			0, 0, 0, 0, 0, 0, 0, 0, 1, 0,
			0, 0, 255, 255, 255, 255, 0, 0, 0, 0,
			49, 54, 55, 50, 49, 48, 48, 54, 53, 0,
			0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
			0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
			0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
			0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
			0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
			0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
			0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
			0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
			0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
			0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
			0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
			0, 0, 0, 0, 0, 0, 0, 0
		};

		private static byte[] faceHeader = new byte[88]
		{
			0, 0, 0, 0, 255, 255, 255, 255, 255, 255,
			255, 255, 0, 255, 255, 255, 0, 0, 0, 0,
			0, 0, 0, 0, 255, 255, 255, 255, 2, 255,
			255, 255, 255, 255, 255, 255, 3, 255, 255, 255,
			0, 0, 0, 0, 255, 255, 255, 255, 0, 0,
			0, 0, 255, 255, 255, 255, 0, 0, 0, 0,
			255, 255, 255, 255, 255, 255, 255, 255, 7, 255,
			255, 255, 0, 0, 0, 0, 255, 255, 255, 255,
			0, 0, 0, 0, 255, 255, 255, 255
		};

		private static byte[] aodHeader = new byte[88]
		{
			0, 0, 0, 0, 0, 0, 0, 0, 255, 255,
			255, 255, 0, 255, 255, 255, 0, 0, 0, 0,
			0, 0, 0, 0, 255, 255, 255, 255, 2, 255,
			255, 255, 255, 255, 255, 255, 3, 255, 255, 255,
			0, 0, 0, 0, 255, 255, 255, 255, 0, 0,
			0, 0, 255, 255, 255, 255, 0, 0, 0, 0,
			255, 255, 255, 255, 255, 255, 255, 255, 7, 255,
			255, 255, 0, 0, 0, 0, 255, 255, 255, 255,
			0, 0, 0, 0, 255, 255, 255, 255
		};

		private const uint OffsetVersion = 16u;

		private const uint OffsetPreview = 32u;

		private const uint OffsetFaceCount = 28u;

		private const uint OffsetFace = 168u;

		private const uint OffsetId = 40u;

		private const int OffsetName = 104;

		private const int ElementSize = 16;

		private const int FaceSize = 88;

		private static int faceCount = 1;

		private static uint offsetData = 168u;

		private static EnumerationHelper enumerationHelper;

		private static bool hasAod = false;

		internal static WatchType Exec(string mainFile, string dstFile)
		{
			string directoryName = Path.GetDirectoryName(mainFile);
			PathHelper.SetRootPath(directoryName);
			if (!Directory.Exists(PathHelper.PathImages))
			{
				throw new Exception("images path is not found");
			}
			string[] files = Directory.GetFiles(directoryName, "*.fprj");
			if (files == null || files.Length < 1)
			{
				throw new Exception("fprj files is not found by path: " + directoryName);
			}
			string[] array = files;
			faceCount = array.Length;
			if (Directory.Exists(PathHelper.PathImagesAod))
			{
				hasAod = true;
				faceCount++;
			}
			FaceProject val = FaceProject.Deserialize(Namespace.Prepare(File.ReadAllText(mainFile)));
			FaceProject val2 = null;
			List<FaceProject> list = new List<FaceProject>();
			string[] array2 = array;
			foreach (string text in array2)
			{
				if (!(text == mainFile))
				{
					FaceProject item = FaceProject.Deserialize(Namespace.Prepare(File.ReadAllText(text)));
					list.Add(item);
				}
			}
			byte[] array3 = header;
			for (int j = 0; j < faceCount; j++)
			{
				byte[] byteArray = BinaryExtender.GetByteArray(faceHeader, 0, faceHeader.Length);
				if (val.DeviceType == 7 || val.DeviceType == 9)
				{
					byteArray[3] = 2;
				}
				array3 = array3.Concat(byteArray).ToArray();
			}
			SetupHeader(array3, val, hasAod);
			if (hasAod)
			{
				files = Directory.GetFiles(directoryName + "/AOD", "*.fprj");
				if (files == null || files.Count() != 1)
				{
					throw new Exception("AOD face file is not found");
				}
				val2 = FaceProject.Deserialize(Namespace.Prepare(File.ReadAllText(files[0])));
				val2.IsAOD = true;
			}
			int num = 0;
			uint num2 = (uint)(168 + faceCount * 88);
			uint baseOffset = num2;
			uint num3 = (uint)CountElementsSize(array3, val, num++, baseOffset);
			if (hasAod)
			{
				baseOffset = num2 + num3;
				num3 += (uint)CountElementsSize(array3, val2, num++, baseOffset);
			}
			foreach (FaceProject item2 in list)
			{
				baseOffset = num2 + num3;
				num3 += (uint)CountElementsSize(array3, item2, num++, baseOffset);
			}
			array3 = BinaryExtender.AppendZero(array3, num3);
			offsetData = (uint)(168 + faceCount * 88) + num3;
			enumerationHelper = new EnumerationHelper(val.DeviceType);
			num = 0;
			array3 = SetupElements(array3, val, num);
			array3 = SetupWidgets(array3, val, num);
			array3 = SetupImage(array3, val, num);
			array3 = SetupImageList(array3, val, num);
			array3 = SetupAnimation(array3, val, num);
			array3 = SetupApp(array3, val, num);
			array3 = SetupAction(array3, val, num);
			array3 = SetupOption(array3, val, num);
			if (hasAod)
			{
				num++;
				array3 = SetupElements(array3, val2, num);
				array3 = SetupWidgets(array3, val2, num);
				array3 = SetupImage(array3, val2, num);
				array3 = SetupImageList(array3, val2, num);
				array3 = SetupAction(array3, val2, num);
				array3 = SetupOption(array3, val2, num);
			}
			foreach (FaceProject item3 in list)
			{
				num++;
				array3 = SetupElements(array3, item3, num);
				array3 = SetupWidgets(array3, item3, num);
				array3 = SetupImage(array3, item3, num);
				array3 = SetupImageList(array3, item3, num);
				array3 = SetupAnimation(array3, item3, num);
				array3 = SetupApp(array3, item3, num);
				array3 = SetupAction(array3, item3, num);
				array3 = SetupOption(array3, item3, num);
			}
			num = 0;
			array3 = SetElementProp(array3, val, num);
			array3 = SetWidgetProp(array3, val, num);
			if (hasAod)
			{
				num++;
				array3 = SetElementProp(array3, val2, num);
				array3 = SetWidgetProp(array3, val2, num);
			}
			try
			{
				foreach (FaceProject item4 in list)
				{
					num++;
					array3 = SetElementProp(array3, item4, num);
					array3 = SetWidgetProp(array3, item4, num);
				}
			}
			catch
			{
			}
			array3 = SetupPreview(array3, val, 0);
			File.WriteAllBytes(dstFile, array3);
			return (WatchType)val.DeviceType;
		}

		private static byte[] SetWidgetProp(byte[] data, FaceProject face, int faceIndex)
		{
			uint num = BinaryExtender.GetDWord(data, GetOffsetFaceEntryBase(faceIndex) + 8 + 56 + 4, 0u);
			List<FaceWidgetImage> source = (from d in face.Screen.Widgets
				where d.IsRef
				select d).OfType<FaceWidgetImage>().ToList();
			foreach (FaceWidget widget in face.Screen.Widgets)
			{
				if (widget is FaceWidgetContainer || widget is FaceWidgetImage || (widget is FaceWidgetImageList && widget.IsAnimation))
				{
					continue;
				}
				uint dWord = BinaryExtender.GetDWord(data, num + 8, 0u);
				uint dWord2 = BinaryExtender.GetDWord(data, num + 12, 0u);
				if (widget is FaceWidgetImageList)
				{
					FaceWidgetImageList val = (FaceWidgetImageList)(object)((widget is FaceWidgetImageList) ? widget : null);
					BinaryExtender.SetWord(data, dWord, FaceItemDataSrc.Parse(val.DataSrcIndex), 1u);
					data[dWord + 3] = 32;
					BinaryExtender.SetDWord(data, dWord + 8, ((FaceWidget)val).ImageId, 0u);
					if (val.HasCustomValues && dWord2 == 16)
					{
						throw new Exception("ImageList[" + widget.Name + "] has incorrect custom values");
					}
					if (((FaceWidget)val).HasAngle)
					{
						BinaryExtender.SetWord(data, dWord + 14, ((FaceWidget)val).GetAngle(), 0u);
					}
					if (val.HasCustomValues)
					{
						BinaryExtender.SetDWord(data, dWord + 12, 512, 0u);
						for (int i = 0; i < val.CustomValues.Length; i++)
						{
							BinaryExtender.SetDWord(data, dWord + 16 + (uint)(i * 4), val.CustomValues[i], 0u);
						}
					}
				}
				else if (widget is FaceWidgetDigitalNum)
				{
					FaceWidgetDigitalNum wgt = (FaceWidgetDigitalNum)(object)((widget is FaceWidgetDigitalNum) ? widget : null);
					BinaryExtender.SetWord(data, dWord, FaceItemDataSrc.Parse(wgt.DataSrcValue), 1u);
					data[dWord + 2] = (byte)wgt.Digits;
					byte b = ((wgt.Blanking == 0) ? ((byte)1) : ((byte)0));
					data[dWord + 3] = (byte)(0x10u | ((uint)(b << 2) & 4u) | ParseAlignment(wgt.Alignment));
					BinaryExtender.SetDWord(data, dWord + 8, ((FaceWidget)wgt).ImageId, 0u);
					data[dWord + 13] = (byte)wgt.Spacing;
					if (face.DeviceType == 3652 || face.DeviceType == 3651)
					{
						BinaryExtender.SetWord(data, dWord + 6, 1000, 0u);
					}
					if (((FaceWidget)wgt).HasAngle)
					{
						BinaryExtender.SetWord(data, dWord + 14, ((FaceWidget)wgt).GetAngle(), 0u);
					}
					FaceWidgetImage val2 = ((IEnumerable<FaceWidgetImage>)source).FirstOrDefault((Func<FaceWidgetImage, bool>)((FaceWidgetImage d) => ((FaceWidget)d).RefName == ((FaceWidget)wgt).Name));
					if (val2 != null)
					{
						BinaryExtender.SetDWord(data, dWord + 16, ((FaceWidget)val2).ImageId, 0u);
					}
				}
				else if (widget is FaceWidgetAnalogClock)
				{
					bool flag = false;
					FaceWidgetAnalogClock val3 = (FaceWidgetAnalogClock)(object)((widget is FaceWidgetAnalogClock) ? widget : null);
					if (val3.HourTargetId != 0)
					{
						BinaryExtender.SetWord(data, dWord, FaceItemDataSrc.Parse("0811"), 1u);
						BinaryExtender.SetDWord(data, dWord + 8, val3.HourImageId, 0u);
						data[dWord + 3] = 48;
						BinaryExtender.SetWord(data, dWord + 6, 1000, 0u);
						data[dWord + 17] = 24;
						BinaryExtender.SetWord(data, dWord + 20, val3.HourImageRotateX, 0u);
						BinaryExtender.SetWord(data, dWord + 22, val3.HourImageRotateY, 0u);
						BinaryExtender.SetWord(data, dWord + 24, 0, 0u);
						BinaryExtender.SetWord(data, dWord + 26, 7200, 0u);
						flag = true;
					}
					if (val3.MinuteTargetId != 0)
					{
						if (flag)
						{
							num += 16;
							dWord = BinaryExtender.GetDWord(data, num + 8, 0u);
							if (dWord == 0)
							{
								throw new ApplicationException("Analog Clock minute image apply failure");
							}
						}
						BinaryExtender.SetWord(data, dWord, FaceItemDataSrc.Parse("1011"), 1u);
						BinaryExtender.SetDWord(data, dWord + 8, val3.MinuteImageId, 0u);
						data[dWord + 3] = 48;
						BinaryExtender.SetWord(data, dWord + 6, 1000, 0u);
						data[dWord + 17] = 60;
						BinaryExtender.SetWord(data, dWord + 20, val3.MinuteImageRotateX, 0u);
						BinaryExtender.SetWord(data, dWord + 22, val3.MinuteImageRotateY, 0u);
						BinaryExtender.SetWord(data, dWord + 24, 0, 0u);
						BinaryExtender.SetWord(data, dWord + 26, 3600, 0u);
						flag = true;
					}
					if (val3.SecondTargetId != 0)
					{
						if (flag)
						{
							num += 16;
							dWord = BinaryExtender.GetDWord(data, num + 8, 0u);
							if (dWord == 0)
							{
								throw new ApplicationException("Analog Clock seconds image apply failure");
							}
						}
						BinaryExtender.SetWord(data, dWord, FaceItemDataSrc.Parse("1811"), 1u);
						BinaryExtender.SetDWord(data, dWord + 8, val3.SecondImageId, 0u);
						data[dWord + 3] = 48;
						BinaryExtender.SetWord(data, dWord + 6, ((FaceWidget)val3).HasSmoothSecondAnimation ? ((FaceWidget)val3).GetSmoothValue() : 1000, 0u);
						data[dWord + 17] = 60;
						BinaryExtender.SetWord(data, dWord + 20, val3.SecondImageRotateX, 0u);
						BinaryExtender.SetWord(data, dWord + 22, val3.SecondImageRotateY, 0u);
						BinaryExtender.SetWord(data, dWord + 24, 0, 0u);
						BinaryExtender.SetWord(data, dWord + 26, 3600, 0u);
					}
				}
				else if (widget is FaceWidgetCircleProgress)
				{
					FaceWidgetCircleProgress val4 = (FaceWidgetCircleProgress)(object)((widget is FaceWidgetCircleProgress) ? widget : null);
					BinaryExtender.SetWord(data, dWord, FaceItemDataSrc.Parse(val4.DbSrcRangeValue), 1u);
					data[dWord + 3] = 64;
					BinaryExtender.SetDWord(data, dWord + 8, ((FaceWidget)val4).ImageId, 0u);
				}
				else if (widget is FaceWidgetCircleProgressPlus)
				{
					FaceWidgetCircleProgressPlus val5 = (FaceWidgetCircleProgressPlus)(object)((widget is FaceWidgetCircleProgressPlus) ? widget : null);
					BinaryExtender.SetWord(data, dWord, FaceItemDataSrc.Parse(val5.DbSrcRangeValue), 1u);
					if (((FaceWidget)val5).Name.ToLower().StartsWith("lineprogress_"))
					{
						data[dWord + 3] = 80;
					}
					else
					{
						data[dWord + 3] = 64;
					}
					BinaryExtender.SetDWord(data, dWord + 8, ((FaceWidget)val5).ImageId, 0u);
					BinaryExtender.SetDWord(data, dWord + 20, val5.RangeMin << 8, 0u);
					BinaryExtender.SetDWord(data, dWord + 24, val5.RangeMax << 8, 0u);
					BinaryExtender.SetWord(data, dWord + 28, val5.RotateX, 0u);
					BinaryExtender.SetWord(data, dWord + 30, val5.RotateY, 0u);
					if (((FaceWidget)val5).Name.ToLower().StartsWith("lineprogress_"))
					{
						BinaryExtender.SetWord(data, dWord + 32, (int)(short)val5.StartAngle, 0u);
						BinaryExtender.SetWord(data, dWord + 34, (int)(short)val5.EndAngle, 0u);
					}
					else
					{
						if (face.DeviceType == 7)
						{
							short num2 = (short)(val5.StartAngle - 90);
							if (num2 < 0)
							{
								num2 = (short)(270 + val5.StartAngle);
							}
							short num3 = (short)(val5.EndAngle - 90);
							if (num3 < 0)
							{
								num3 = (short)(270 + val5.EndAngle);
							}
							short num4 = 0;
							num4 = (short)((num3 - num2 < 360) ? ((num3 - num2 > 180) ? ((short)(-((num2 - num3) * 10))) : ((short)((num3 - num2) * 10))) : 0);
							BinaryExtender.SetWord(data, dWord + 32, num2 * 10, 0u);
							BinaryExtender.SetWord(data, dWord + 34, (int)num4, 0u);
						}
						else
						{
							BinaryExtender.SetWord(data, dWord + 32, (short)val5.StartAngle * 10, 0u);
							BinaryExtender.SetWord(data, dWord + 34, (short)((short)val5.EndAngle - (short)val5.StartAngle) * 10, 0u);
						}
						BinaryExtender.SetWord(data, dWord + 36, val5.Radius, 0u);
					}
					BinaryExtender.SetWord(data, dWord + 38, val5.LineWidth, 0u);
					data[dWord + 16] = ((val5.ButtonCapEndingStyleEnabled != 1) ? ((byte)1) : ((byte)0));
				}
				num += 16;
			}
			return data;
		}

		private static byte ParseAlignment(int alignment)
		{
			return alignment switch
			{
				1 => 2, 
				2 => 0, 
				_ => 1, 
			};
		}

		private static byte[] SetElementProp(byte[] data, FaceProject face, int faceIndex)
		{
			uint num = BinaryExtender.GetDWord(data, GetOffsetFaceEntryBase(faceIndex) + 8 + 4, 0u);
			foreach (FaceWidget widget in face.Screen.Widgets)
			{
				if (widget is FaceWidgetImage && widget.IsRef)
				{
					continue;
				}
				uint dWord = BinaryExtender.GetDWord(data, num + 8, 0u);
				int num2 = widget.X;
				int num3 = widget.Y;
				FaceWidget obj = ((widget is FaceWidgetContainer) ? widget : null);
				if (obj != null && obj.IsApp)
				{
					BinaryExtender.SetDWord(data, dWord, widget.TargetId, 0u);
					BinaryExtender.SetDWord(data, dWord + 8, 0, 0u);
					BinaryExtender.SetDWord(data, dWord + 12, 0, 0u);
				}
				else if (widget is FaceWidgetImage)
				{
					if (((widget is FaceWidgetImage) ? widget : null).IsButton || ((widget is FaceWidgetImage) ? widget : null).IsApp)
					{
						data = ActionFactory.GetPacker((WatchType)face.DeviceType).SetElement(data, dWord, widget);
						BinaryExtender.SetDWord(data, dWord, widget.TargetId, 0u);
					}
					else
					{
						BinaryExtender.SetDWord(data, dWord, widget.ImageId, 0u);
					}
				}
				else if (widget is FaceWidgetDigitalNum)
				{
					FaceWidgetDigitalNum val = (FaceWidgetDigitalNum)(object)((widget is FaceWidgetDigitalNum) ? widget : null);
					string text = val.BitmapList.Split(new char[1] { '|' })[0];
					text = (face.IsAOD ? PathHelper.PathImagesAod : PathHelper.PathImages) + "/" + text;
					int bitmapWidth = MagikHelper.GetBitmapWidth(text);
					if (val.Alignment == 1)
					{
						num2 += bitmapWidth * val.Digits / 2;
					}
					else if (val.Alignment == 2)
					{
						num2 += bitmapWidth * val.Digits;
					}
					BinaryExtender.SetDWord(data, dWord, widget.TargetId, 0u);
				}
				else if (widget is FaceWidgetAnalogClock)
				{
					bool flag = false;
					FaceWidgetAnalogClock val2 = (FaceWidgetAnalogClock)(object)((widget is FaceWidgetAnalogClock) ? widget : null);
					if (val2.HourTargetId != 0)
					{
						int num4 = ((FaceWidget)val2).X + ((FaceWidget)val2).Width / 2;
						int num5 = ((FaceWidget)val2).Y + ((FaceWidget)val2).Height / 2;
						num2 = num4 - val2.HourImageRotateX;
						num3 = num5 - val2.HourImageRotateY;
						BinaryExtender.SetWord(data, dWord + 4, num2, 0u);
						BinaryExtender.SetWord(data, dWord + 6, num3, 0u);
						BinaryExtender.SetDWord(data, dWord, val2.HourTargetId, 0u);
						flag = true;
					}
					if (val2.MinuteTargetId != 0)
					{
						if (flag)
						{
							num += 16;
							dWord = BinaryExtender.GetDWord(data, num + 8, 0u);
							int num6 = ((FaceWidget)val2).X + ((FaceWidget)val2).Width / 2;
							int num7 = ((FaceWidget)val2).Y + ((FaceWidget)val2).Height / 2;
							num2 = num6 - val2.MinuteImageRotateX;
							num3 = num7 - val2.MinuteImageRotateY;
							BinaryExtender.SetWord(data, dWord + 4, num2, 0u);
							BinaryExtender.SetWord(data, dWord + 6, num3, 0u);
						}
						BinaryExtender.SetDWord(data, dWord, val2.MinuteTargetId, 0u);
						flag = true;
					}
					if (val2.SecondTargetId != 0)
					{
						if (flag)
						{
							num += 16;
							dWord = BinaryExtender.GetDWord(data, num + 8, 0u);
							int num8 = ((FaceWidget)val2).X + ((FaceWidget)val2).Width / 2;
							int num9 = ((FaceWidget)val2).Y + ((FaceWidget)val2).Height / 2;
							num2 = num8 - val2.SecondImageRotateX;
							num3 = num9 - val2.SecondImageRotateY;
							BinaryExtender.SetWord(data, dWord + 4, num2, 0u);
							BinaryExtender.SetWord(data, dWord + 6, num3, 0u);
						}
						BinaryExtender.SetDWord(data, dWord, val2.SecondTargetId, 0u);
						flag = true;
					}
				}
				else if (widget is FaceWidgetCircleProgress)
				{
					BinaryExtender.SetDWord(data, dWord, widget.TargetId, 0u);
				}
				else if (widget is FaceWidgetCircleProgressPlus)
				{
					BinaryExtender.SetDWord(data, dWord, widget.TargetId, 0u);
				}
				else if (widget is FaceWidgetImageList)
				{
					if (widget.IsAnimation)
					{
						BinaryExtender.SetDWord(data, dWord, widget.AnimationId, 0u);
					}
					else
					{
						BinaryExtender.SetDWord(data, dWord, widget.TargetId, 0u);
					}
				}
				else
				{
					BinaryExtender.SetDWord(data, dWord, widget.TargetId, 0u);
				}
				BinaryExtender.SetWord(data, dWord + 4, num2, 0u);
				BinaryExtender.SetWord(data, dWord + 6, num3, 0u);
				num += 16;
			}
			return data;
		}

		private static byte[] SetupPreview(byte[] data, FaceProject face, int faceIndex)
		{
			//IL_0090: Unknown result type (might be due to invalid IL or missing references)
			//IL_0092: Unknown result type (might be due to invalid IL or missing references)
			//IL_00a4: Unknown result type (might be due to invalid IL or missing references)
			//IL_00a9: Unknown result type (might be due to invalid IL or missing references)
			//IL_00ad: Unknown result type (might be due to invalid IL or missing references)
			//IL_0112: Unknown result type (might be due to invalid IL or missing references)
			uint num = GetOffsetFaceEntryBase(faceIndex) + 4;
			if (string.IsNullOrWhiteSpace(face.Screen.Bitmap))
			{
				throw new Exception("preview file is missing");
			}
			string text = PathHelper.PathImages + "/" + face.Screen.Bitmap;
			bool flag = face.Screen.Bitmap.ToLower()
				.Contains("_rgba");
			if (!File.Exists(text))
			{
				throw new Exception("preview file is missing");
			}
			BinaryExtender.SetDWord(data, 32u, offsetData, 0u);
			BinaryExtender.SetDWord(data, num, offsetData, 0u);
			WatchType val = (WatchType)face.DeviceType;
			int width;
			int height;
			byte[] bitmapFromPng = MagikHelper.GetBitmapFromPng(val, text, 0, out width, out height);
			if (WatchDetector.GetWatchType(width, height) != val)
			{
				(int, int) watchPreviewSize = WatchDetector.GetWatchPreviewSize(val);
				if (width != watchPreviewSize.Item1 || height != watchPreviewSize.Item2)
				{
					throw new Exception($"Preview has wrong size: {width}x{height}, expected: {watchPreviewSize.Item1}x{watchPreviewSize.Item2}");
				}
			}
			IDataCompressor compressor = ImageCompressFactory.GetCompressor(val, flag, false, false);
			byte[] array = null;
			try
			{
				array = (compressor.RequiredCompressWithParams ? compressor.Compress(bitmapFromPng, width, height, 0u) : compressor.Compress(bitmapFromPng));
			}
			catch (Exception ex)
			{
				throw new ApplicationException("Failed to compress preview: " + ex.Message);
			}
			uint num2 = (uint)(12 + array.Length);
			uint num3 = offsetData;
			offsetData += BinaryExtender.GetDWordAligned(num2);
			data = BinaryExtender.AppendZero(data, (uint)(offsetData - data.Length));
			BinaryExtender.SetByteArray(data, num3, compressor.GetHeader());
			BinaryExtender.SetWord(data, num3 + 4, width, 0u);
			BinaryExtender.SetWord(data, num3 + 6, height, 0u);
			BinaryExtender.SetDWord(data, num3 + 8, array.Length, 0u);
			BinaryExtender.SetByteArray(data, num3 + 12, array);
			return data;
		}

		private static byte[] SetupElements(byte[] data, FaceProject face, int faceIndex)
		{
			int num = face.Screen.Widgets.Sum(delegate(FaceWidget w)
			{
				if (w is FaceWidgetImage && !w.IsRef)
				{
					return 1;
				}
				if (w is FaceWidgetAnalogClock)
				{
					int num4 = 0;
					FaceWidget obj = ((w is FaceWidgetAnalogClock) ? w : null);
					if (!string.IsNullOrEmpty(((FaceWidgetAnalogClock)obj).HourHandImage))
					{
						num4++;
					}
					if (!string.IsNullOrEmpty(((FaceWidgetAnalogClock)obj).MinuteHandImage))
					{
						num4++;
					}
					if (!string.IsNullOrEmpty(((FaceWidgetAnalogClock)obj).SecondHandImage))
					{
						num4++;
					}
					return num4;
				}
				return 1;
			});
			uint num2 = GetOffsetFaceEntryBase(faceIndex) + 8 + 4;
			uint num3 = BinaryExtender.GetDWord(data, num2, 0u);
			for (int i = 0; i < num; i++)
			{
				data[num3] = (byte)i;
				BinaryExtender.SetDWord(data, num3 + 8, offsetData, 0u);
				data[num3 + 12] = 16;
				offsetData += 16u;
				num3 += 16;
			}
			data = BinaryExtender.AppendZero(data, (uint)(offsetData - data.Length));
			return data;
		}

		private static byte[] SetupWidgets(byte[] data, FaceProject face, int faceIndex)
		{
			enumerationHelper.ResetWidgetIndex();
			face.Screen.Widgets.Sum(delegate(FaceWidget w)
			{
				if (w is FaceWidgetImage)
				{
					return 0;
				}
				if (w is FaceWidgetImageList)
				{
					return (!w.IsAnimation) ? 1 : 0;
				}
				if (w is FaceWidgetAnalogClock)
				{
					int num3 = 0;
					FaceWidget obj2 = ((w is FaceWidgetAnalogClock) ? w : null);
					if (!string.IsNullOrEmpty(((FaceWidgetAnalogClock)obj2).HourHandImage))
					{
						num3++;
					}
					if (!string.IsNullOrEmpty(((FaceWidgetAnalogClock)obj2).MinuteHandImage))
					{
						num3++;
					}
					if (!string.IsNullOrEmpty(((FaceWidgetAnalogClock)obj2).SecondHandImage))
					{
						num3++;
					}
					return num3;
				}
				FaceWidget obj3 = ((w is FaceWidgetContainer) ? w : null);
				return (obj3 == null || !obj3.IsApp) ? 1 : 0;
			});
			uint num = GetOffsetFaceEntryBase(faceIndex) + 8 + 56 + 4;
			num = BinaryExtender.GetDWord(data, num, 0u);
			foreach (FaceWidget widget in face.Screen.Widgets)
			{
				if (widget is FaceWidgetImage || (widget is FaceWidgetImageList && widget.IsAnimation))
				{
					continue;
				}
				FaceWidget obj = ((widget is FaceWidgetContainer) ? widget : null);
				if (obj != null && obj.IsApp)
				{
					continue;
				}
				data[num] = enumerationHelper.GetWidgetIndex();
				data[num + 3] = 7;
				BinaryExtender.SetDWord(data, num + 8, offsetData, 0u);
				uint num2 = 16u;
				if (widget is FaceWidgetImageList)
				{
					FaceWidgetImageList val = (FaceWidgetImageList)(object)((widget is FaceWidgetImageList) ? widget : null);
					widget.TargetId = BinaryExtender.GetDWord(data, num, 0u);
					num2 = widget.WidgetSize;
					if (val.HasCustomValues)
					{
						num2 = ((FaceWidget)val).WidgetSize;
					}
				}
				else if (widget is FaceWidgetDigitalNum)
				{
					widget.TargetId = BinaryExtender.GetDWord(data, num, 0u);
					num2 = widget.WidgetSize;
				}
				else if (widget is FaceWidgetAnalogClock)
				{
					bool flag = false;
					num2 = widget.WidgetSize;
					FaceWidgetAnalogClock val2 = (FaceWidgetAnalogClock)(object)((widget is FaceWidgetAnalogClock) ? widget : null);
					if (!string.IsNullOrEmpty(val2.HourHandImage))
					{
						val2.HourTargetId = BinaryExtender.GetDWord(data, num, 0u);
						flag = true;
					}
					if (!string.IsNullOrEmpty(val2.MinuteHandImage))
					{
						if (flag)
						{
							BinaryExtender.SetDWord(data, num + 12, num2, 0u);
							offsetData += num2;
							num += 16;
							data[num] = enumerationHelper.GetWidgetIndex();
							data[num + 3] = 7;
							BinaryExtender.SetDWord(data, num + 8, offsetData, 0u);
						}
						val2.MinuteTargetId = BinaryExtender.GetDWord(data, num, 0u);
						flag = true;
					}
					if (!string.IsNullOrEmpty(val2.SecondHandImage))
					{
						if (flag)
						{
							BinaryExtender.SetDWord(data, num + 12, num2, 0u);
							offsetData += num2;
							num += 16;
							data[num] = enumerationHelper.GetWidgetIndex();
							data[num + 3] = 7;
							BinaryExtender.SetDWord(data, num + 8, offsetData, 0u);
						}
						val2.SecondTargetId = BinaryExtender.GetDWord(data, num, 0u);
					}
				}
				else if (widget is FaceWidgetCircleProgress)
				{
					widget.TargetId = BinaryExtender.GetDWord(data, num, 0u);
					num2 = ((face.DeviceType != 7) ? widget.WidgetSize : 52u);
				}
				else if (widget is FaceWidgetCircleProgressPlus)
				{
					widget.TargetId = BinaryExtender.GetDWord(data, num, 0u);
					num2 = ((face.DeviceType != 7) ? widget.WidgetSize : 52u);
				}
				BinaryExtender.SetDWord(data, num + 12, num2, 0u);
				offsetData += num2;
				num += 16;
			}
			data = BinaryExtender.AppendZero(data, (uint)(offsetData - data.Length));
			return data;
		}

		private static byte[] SetupAnimation(byte[] data, FaceProject face, int faceIndex)
		{
			int num = 0;
			uint num2 = GetOffsetFaceEntryBase(faceIndex) + 8 + 32;
			uint dWord = BinaryExtender.GetDWord(data, num2, 0u);
			num2 = GetOffsetFaceEntryBase(faceIndex) + 8 + 32 + 4;
			num2 = BinaryExtender.GetDWord(data, num2, 0u);
			if (dWord == 0)
			{
				return data;
			}
			Console.WriteLine("Found animation: packing..");
			int num3 = 12;
			foreach (FaceWidget item in face.Screen.Widgets.Where(delegate(FaceWidget w)
			{
				FaceWidget obj2 = ((w is FaceWidgetImageList) ? w : null);
				return obj2 != null && obj2.IsAnimation;
			}))
			{
				data[num2] = (byte)num++;
				data[num2 + 3] = 4;
				BinaryExtender.SetDWord(data, num2 + 8, offsetData, 0u);
				BinaryExtender.SetDWord(data, num2 + 12, num3, 0u);
				FaceWidget obj = ((item is FaceWidgetImageList) ? item : null);
				uint imageId = obj.ImageId;
				obj.AnimationId = BinaryExtender.GetDWord(data, num2, 0u);
				uint num4 = offsetData;
				offsetData += (uint)num3;
				data = BinaryExtender.AppendZero(data, (uint)(offsetData - data.Length));
				Tuple<int, int> animationData = AnimationHelper.GetAnimationData(item);
				BinaryExtender.SetDWord(data, num4, imageId, 0u);
				BinaryExtender.SetWord(data, num4 + 6, animationData.Item1, 0u);
				BinaryExtender.SetWord(data, num4 + 8, animationData.Item2, 0u);
				num2 += 16;
			}
			return data;
		}

		private static byte[] SetupOption(byte[] data, FaceProject face, int faceIndex)
		{
			int num = 0;
			uint num2 = GetOffsetFaceEntryBase(faceIndex) + 8 + 64;
			uint dWord = BinaryExtender.GetDWord(data, num2, 0u);
			num2 = GetOffsetFaceEntryBase(faceIndex) + 8 + 64 + 4;
			num2 = BinaryExtender.GetDWord(data, num2, 0u);
			if (dWord == 0)
			{
				return data;
			}
			int num3 = (int)(4 * dWord + 4);
			foreach (FaceWidget item in from w in face.Screen.Widgets
				where false
				select w)
			{
				data[num2] = (byte)num++;
				data[num2 + 3] = 8;
				BinaryExtender.SetDWord(data, num2 + 8, offsetData, 0u);
				BinaryExtender.SetDWord(data, num2 + 12, num3, 0u);
				FaceWidget obj = ((item is FaceWidgetImage) ? item : null);
				uint targetId = obj.TargetId;
				obj.ActionId = BinaryExtender.GetDWord(data, num2, 0u);
				uint num4 = offsetData;
				offsetData += (uint)num3;
				data = BinaryExtender.AppendZero(data, (uint)(offsetData - data.Length));
				BinaryExtender.SetDWord(data, num4, dWord, 0u);
				for (uint num5 = 0u; num5 < dWord; num5++)
				{
					BinaryExtender.SetDWord(data, num4 + 4 + 4 * num5, targetId, 0u);
				}
				num2 += 16;
			}
			return data;
		}

		private static byte[] SetupAction(byte[] data, FaceProject face, int faceIndex)
		{
			int num = 0;
			uint num2 = GetOffsetFaceEntryBase(faceIndex) + 8 + 72;
			uint dWord = BinaryExtender.GetDWord(data, num2, 0u);
			num2 = GetOffsetFaceEntryBase(faceIndex) + 8 + 72 + 4;
			num2 = BinaryExtender.GetDWord(data, num2, 0u);
			if (dWord == 0)
			{
				return data;
			}
			foreach (FaceWidget item in from w in face.Screen.Widgets
				where w is FaceWidgetImage && (w.IsButton || w.IsApp)
				select w)
			{
				data[num2] = (byte)num++;
				data[num2 + 3] = 9;
				BinaryExtender.SetDWord(data, num2 + 8, offsetData, 0u);
				FaceWidgetImage val = (FaceWidgetImage)(object)((item is FaceWidgetImage) ? item : null);
				((FaceWidget)val).TargetId = BinaryExtender.GetDWord(data, num2, 0u);
				if (!Enumerable.Contains(((FaceWidget)val).Name, '[') || !Enumerable.Contains(((FaceWidget)val).Name, ']'))
				{
					throw new ApplicationException("Failed to pack button action: missing or wrong app name");
				}
				try
				{
					string text = ((FaceWidget)val).Name.Split('[', ']')[1];
					IActionPacker packer = ActionFactory.GetPacker((WatchType)face.DeviceType);
					int actionSize = packer.GetActionSize(text);
					BinaryExtender.SetDWord(data, num2 + 12, actionSize, 0u);
					uint num3 = offsetData;
					offsetData += (uint)actionSize;
					data = BinaryExtender.AppendZero(data, (uint)(offsetData - data.Length));
					data = packer.Pack(text, data, num3, val);
				}
				catch
				{
					throw new ApplicationException("Failed to pack button action: missing or wrong app name");
				}
				num2 += 16;
			}
			return data;
		}

		private static byte[] SetupApp(byte[] data, FaceProject face, int faceIndex)
		{
			enumerationHelper.ResetAppIndex();
			uint num = GetOffsetFaceEntryBase(faceIndex) + 8 + 40;
			uint dWord = BinaryExtender.GetDWord(data, num, 0u);
			num = GetOffsetFaceEntryBase(faceIndex) + 8 + 40 + 4;
			num = BinaryExtender.GetDWord(data, num, 0u);
			if (dWord == 0)
			{
				return data;
			}
			List<FaceWidgetContainer> source = (from w in face.Screen.Widgets.OfType<FaceWidgetContainer>()
				where ((FaceWidget)w).IsApp
				select w).ToList();
			foreach (string appFile in AppHelper.GetAppFileList())
			{
				data[num] = enumerationHelper.GetAppIndex();
				data[num + 3] = 5;
				BinaryExtender.SetDWord(data, num + 8, offsetData, 0u);
				if (!File.Exists(appFile))
				{
					throw new ApplicationException("App packing filed, missing file: " + appFile);
				}
				byte[] array = File.ReadAllBytes(appFile);
				string text = appFile.Replace(PathHelper.PathApp + "/", "").Replace('\\', '/');
				string escAppName = "app_" + Uri.EscapeDataString(text);
				FaceWidgetContainer val = ((IEnumerable<FaceWidgetContainer>)source).FirstOrDefault((Func<FaceWidgetContainer, bool>)((FaceWidgetContainer w) => ((FaceWidget)w).Name == escAppName));
				if (val != null)
				{
					((FaceWidget)val).TargetId = BinaryExtender.GetDWord(data, num, 0u);
				}
				int num2 = 20 + text.Length + array.Length;
				int dWordAligned = BinaryExtender.GetDWordAligned(num2);
				BinaryExtender.SetDWord(data, num + 12, num2, 0u);
				uint num3 = offsetData;
				offsetData += (uint)dWordAligned;
				data = BinaryExtender.AppendZero(data, (uint)(offsetData - data.Length));
				BinaryExtender.SetDWord(data, num3, array.Length | (text.Length << 24), 0u);
				BinaryExtender.SetByteArray(data, num3 + 20, Encoding.ASCII.GetBytes(text));
				BinaryExtender.SetByteArray(data, (int)(num3 + 20 + text.Length), array);
				num += 16;
			}
			return data;
		}

		private static byte[] SetupImage(byte[] data, FaceProject face, int faceIndex)
		{
			enumerationHelper.ResetIndex();
			uint num = GetOffsetFaceEntryBase(faceIndex) + 8 + 16 + 4;
			num = BinaryExtender.GetDWord(data, num, 0u);
			foreach (FaceWidget item in face.Screen.Widgets.Where(delegate(FaceWidget w)
			{
				if (w is FaceWidgetImage)
				{
					return true;
				}
				if (w is FaceWidgetAnalogClock)
				{
					return true;
				}
				if (w is FaceWidgetCircleProgress)
				{
					return true;
				}
				return w is FaceWidgetCircleProgressPlus;
			}))
			{
				data[num] = enumerationHelper.GetImageIndex();
				data[num + 3] = 2;
				BinaryExtender.SetDWord(data, num + 8, offsetData, 0u);
				if (item is FaceWidgetImage)
				{
					FaceWidgetImage val = (FaceWidgetImage)(object)((item is FaceWidgetImage) ? item : null);
					((FaceWidget)val).ImageId = BinaryExtender.GetDWord(data, num, 0u);
					string imgFile = (face.IsAOD ? PathHelper.PathImagesAod : PathHelper.PathImages) + "/" + val.Bitmap;
					bool isRGBA = item.IsRGBA;
					PackImageData(ref data, face, ref num, imgFile, isRGBA);
				}
				if (item is FaceWidgetAnalogClock)
				{
					bool flag = false;
					FaceWidgetAnalogClock val2 = (FaceWidgetAnalogClock)(object)((item is FaceWidgetAnalogClock) ? item : null);
					if (!string.IsNullOrEmpty(val2.HourHandImage))
					{
						val2.HourImageId = BinaryExtender.GetDWord(data, num, 0u);
						string imgFile2 = (face.IsAOD ? PathHelper.PathImagesAod : PathHelper.PathImages) + "/" + val2.HourHandImage;
						PackImageData(ref data, face, ref num, imgFile2, withAlfa: true);
						flag = true;
					}
					if (!string.IsNullOrEmpty(val2.MinuteHandImage))
					{
						if (flag)
						{
							data[num] = enumerationHelper.GetImageIndex();
							data[num + 3] = 2;
							BinaryExtender.SetDWord(data, num + 8, offsetData, 0u);
						}
						flag = true;
						val2.MinuteImageId = BinaryExtender.GetDWord(data, num, 0u);
						string imgFile3 = (face.IsAOD ? PathHelper.PathImagesAod : PathHelper.PathImages) + "/" + val2.MinuteHandImage;
						PackImageData(ref data, face, ref num, imgFile3, withAlfa: true);
					}
					if (!string.IsNullOrEmpty(val2.SecondHandImage))
					{
						if (flag)
						{
							data[num] = enumerationHelper.GetImageIndex();
							data[num + 3] = 2;
							BinaryExtender.SetDWord(data, num + 8, offsetData, 0u);
						}
						val2.SecondImageId = BinaryExtender.GetDWord(data, num, 0u);
						string imgFile4 = PathHelper.PathImages + "/" + val2.SecondHandImage;
						PackImageData(ref data, face, ref num, imgFile4, withAlfa: true);
					}
				}
				else if (item is FaceWidgetCircleProgress)
				{
					FaceWidgetCircleProgress val3 = (FaceWidgetCircleProgress)(object)((item is FaceWidgetCircleProgress) ? item : null);
					((FaceWidget)val3).ImageId = BinaryExtender.GetDWord(data, num, 0u);
					string imgFile5 = (face.IsAOD ? PathHelper.PathImagesAod : PathHelper.PathImages) + "/" + val3.ForegroundImage;
					bool isRGBA2 = item.IsRGBA;
					PackImageData(ref data, face, ref num, imgFile5, isRGBA2);
				}
				else if (item is FaceWidgetCircleProgressPlus)
				{
					FaceWidgetCircleProgressPlus val4 = (FaceWidgetCircleProgressPlus)(object)((item is FaceWidgetCircleProgressPlus) ? item : null);
					((FaceWidget)val4).ImageId = BinaryExtender.GetDWord(data, num, 0u);
					string imgFile6 = (face.IsAOD ? PathHelper.PathImagesAod : PathHelper.PathImages) + "/" + val4.ForegroundImage;
					bool isRGBA3 = item.IsRGBA;
					PackImageData(ref data, face, ref num, imgFile6, isRGBA3);
				}
			}
			return data;
		}

		private static void PackImageData(ref byte[] data, FaceProject face, ref uint offset, string imgFile, bool withAlfa = false)
		{
			int width;
			int height;
			byte[] bitmapFromPng = MagikHelper.GetBitmapFromPng((WatchType)face.DeviceType, imgFile, 0, out width, out height);
			IDataCompressor compressor = ImageCompressFactory.GetCompressor((WatchType)face.DeviceType, withAlfa, false, false);
			byte[] array = null;
			try
			{
				array = (compressor.RequiredCompressWithParams ? compressor.Compress(bitmapFromPng, width, height, 0u) : compressor.Compress(bitmapFromPng));
			}
			catch (Exception ex)
			{
				throw new ApplicationException("Failed to compress image[" + Path.GetFileName(imgFile) + "]: " + ex.Message);
			}
			uint num = (uint)(12 + array.Length);
			uint num2 = offsetData;
			BinaryExtender.SetDWord(data, offset + 12, num, 0u);
			offsetData += BinaryExtender.GetDWordAligned(num);
			offset += 16u;
			data = BinaryExtender.AppendZero(data, (uint)(offsetData - data.Length));
			BinaryExtender.SetByteArray(data, num2, compressor.GetHeader());
			BinaryExtender.SetWord(data, num2 + 4, width, 0u);
			BinaryExtender.SetWord(data, num2 + 6, height, 0u);
			BinaryExtender.SetDWord(data, num2 + 8, array.Length, 0u);
			BinaryExtender.SetByteArray(data, num2 + 12, array);
		}

		private static byte[] SetupImageList(byte[] data, FaceProject face, int faceIndex, bool withAlfa = false)
		{
			enumerationHelper.ResetListIndex();
			uint num = GetOffsetFaceEntryBase(faceIndex) + 8 + 24 + 4;
			num = BinaryExtender.GetDWord(data, num, 0u);
			Dictionary<int, uint> dictionary = new Dictionary<int, uint>();
			bool flag = false;
			foreach (FaceWidget item in face.Screen.Widgets.Where(delegate(FaceWidget w)
			{
				if (w is FaceWidgetImageList)
				{
					return true;
				}
				return w is FaceWidgetDigitalNum;
			}))
			{
				int? num2 = null;
				int? num3 = null;
				int width = 0;
				int height = 0;
				int num4 = 0;
				byte[] array = null;
				withAlfa = !item.IsRGB;
				if (item is FaceWidgetImageList)
				{
					FaceWidgetImageList val = (FaceWidgetImageList)(object)((item is FaceWidgetImageList) ? item : null);
					int bitmapListHashCode = val.BitmapListHashCode;
					if (dictionary.ContainsKey(bitmapListHashCode))
					{
						flag = true;
						((FaceWidget)val).ImageId = dictionary[bitmapListHashCode];
					}
					else
					{
						data[num] = enumerationHelper.GetImageListIndex();
						data[num + 3] = 3;
						BinaryExtender.SetDWord(data, num + 8, offsetData, 0u);
						flag = false;
						uint dWord = BinaryExtender.GetDWord(data, num, 0u);
						dictionary.Add(bitmapListHashCode, dWord);
						((FaceWidget)val).ImageId = dWord;
						string[] array2 = val.BitmapList.Split(new char[1] { '|' });
						num4 = array2.Length;
						array2 = array2.Select((string s) => s.Split(new char[1] { ':' })[1]).ToArray();
						array2 = array2.Select((string s) => (face.IsAOD ? PathHelper.PathImagesAod : PathHelper.PathImages) + "/" + s).ToArray();
						array = MagikHelper.GetBitmapFromPngList((WatchType)face.DeviceType, array2, 0, out width, out height);
						if (num2.HasValue && num2 != width)
						{
							throw new Exception("All images in list must have the same width");
						}
						if (num3.HasValue && num3 != height)
						{
							throw new Exception("All images in list must have the same height");
						}
						num2 = width;
						num3 = height;
					}
				}
				else if (item is FaceWidgetDigitalNum)
				{
					FaceWidgetDigitalNum val2 = (FaceWidgetDigitalNum)(object)((item is FaceWidgetDigitalNum) ? item : null);
					int bitmapListHashCode2 = val2.BitmapListHashCode;
					if (dictionary.ContainsKey(bitmapListHashCode2))
					{
						flag = true;
						((FaceWidget)val2).ImageId = dictionary[bitmapListHashCode2];
					}
					else
					{
						data[num] = enumerationHelper.GetImageListIndex();
						data[num + 3] = 3;
						BinaryExtender.SetDWord(data, num + 8, offsetData, 0u);
						flag = false;
						uint dWord2 = BinaryExtender.GetDWord(data, num, 0u);
						dictionary.Add(bitmapListHashCode2, dWord2);
						((FaceWidget)val2).ImageId = dWord2;
						string[] array3 = val2.BitmapList.Split(new char[1] { '|' });
						num4 = array3.Length;
						array3 = array3.Select((string s) => (face.IsAOD ? PathHelper.PathImagesAod : PathHelper.PathImages) + "/" + s).ToArray();
						array = MagikHelper.GetBitmapFromPngList((WatchType)face.DeviceType, array3, 0, out width, out height);
						if (num2.HasValue && num2 != width)
						{
							throw new Exception("All images in list must have the same width");
						}
						if (num3.HasValue && num3 != height)
						{
							throw new Exception("All images in list must have the same height");
						}
						num2 = width;
						num3 = height;
					}
				}
				if (flag)
				{
					continue;
				}
				IDataCompressor compressor = ImageCompressFactory.GetCompressor((WatchType)face.DeviceType, item.Name, withAlfa, true, false);
				uint num5 = offsetData;
				uint num6 = (uint)(12 + array.Length);
				byte[] array4 = new byte[num4 * 4];
				byte[] array5 = new byte[0];
				if (compressor.HasCompression)
				{
					int num7 = 0;
					try
					{
						int num8 = width * 4 * height;
						for (int i = 0; i < num4; i++)
						{
							num7 = i;
							byte[] array6 = array.Skip(i * num8).Take(num8).ToArray();
							byte[] array7 = (compressor.RequiredCompressWithParams ? compressor.Compress(array6, width, height, 0u) : compressor.Compress(array6));
							BinaryExtender.SetDWord(array4, (uint)(4 * i), (uint)array7.Length, 0u);
							array5 = array5.Concat(array7).ToArray();
						}
						num6 = (uint)(12 + array4.Length + array5.Length);
					}
					catch (Exception ex)
					{
						throw new ApplicationException($"Compression failed for imageList[{num7}]: {item.Name}, Check that all images has the same width/height, {ex.Message}");
					}
				}
				BinaryExtender.SetDWord(data, num + 12, num6, 0u);
				offsetData += BinaryExtender.GetDWordAligned(num6);
				num += 16;
				data = BinaryExtender.AppendZero(data, (uint)(offsetData - data.Length));
				BinaryExtender.SetByteArray(data, num5, compressor.GetHeader());
				data[num5 + 1] = (byte)num4;
				BinaryExtender.SetWord(data, num5 + 4, width, 0u);
				BinaryExtender.SetWord(data, num5 + 6, height, 0u);
				if (compressor.HasCompression)
				{
					BinaryExtender.SetDWord(data, num5 + 8, array5.Length, 0u);
					BinaryExtender.SetByteArray(data, num5 + 12, array4.Concat(array5).ToArray());
				}
				else
				{
					BinaryExtender.SetDWord(data, num5 + 8, array.Length, 0u);
					BinaryExtender.SetByteArray(data, num5 + 12, array);
				}
			}
			return data;
		}

		private static int CountElementsSize(byte[] data, FaceProject face, int faceIndex, uint baseOffset)
		{
			int num = face.Screen.Widgets.Sum(delegate(FaceWidget w)
			{
				if (w is FaceWidgetImage && !w.IsRef)
				{
					return 1;
				}
				if (w is FaceWidgetAnalogClock)
				{
					int num28 = 0;
					FaceWidget obj7 = ((w is FaceWidgetAnalogClock) ? w : null);
					if (!string.IsNullOrEmpty(((FaceWidgetAnalogClock)obj7).HourHandImage))
					{
						num28++;
					}
					if (!string.IsNullOrEmpty(((FaceWidgetAnalogClock)obj7).MinuteHandImage))
					{
						num28++;
					}
					if (!string.IsNullOrEmpty(((FaceWidgetAnalogClock)obj7).SecondHandImage))
					{
						num28++;
					}
					return num28;
				}
				return 1;
			});
			int num2 = num * 16;
			int num3 = face.Screen.Widgets.Sum(delegate(FaceWidget w)
			{
				if (w is FaceWidgetImage)
				{
					return 1;
				}
				if (w is FaceWidgetCircleProgress)
				{
					int num25 = 0;
					FaceWidget obj4 = ((w is FaceWidgetCircleProgress) ? w : null);
					if (!string.IsNullOrEmpty(((FaceWidgetCircleProgress)obj4).ForegroundImage))
					{
						num25++;
					}
					if (!string.IsNullOrEmpty(((FaceWidgetCircleProgress)obj4).BackgroundImage))
					{
						num25++;
					}
					return num25;
				}
				if (w is FaceWidgetCircleProgressPlus)
				{
					int num26 = 0;
					FaceWidget obj5 = ((w is FaceWidgetCircleProgressPlus) ? w : null);
					if (!string.IsNullOrEmpty(((FaceWidgetCircleProgressPlus)obj5).ForegroundImage))
					{
						num26++;
					}
					if (!string.IsNullOrEmpty(((FaceWidgetCircleProgressPlus)obj5).BackgroundImage))
					{
						num26++;
					}
					return num26;
				}
				if (w is FaceWidgetAnalogClock)
				{
					int num27 = 0;
					FaceWidget obj6 = ((w is FaceWidgetAnalogClock) ? w : null);
					if (!string.IsNullOrEmpty(((FaceWidgetAnalogClock)obj6).HourHandImage))
					{
						num27++;
					}
					if (!string.IsNullOrEmpty(((FaceWidgetAnalogClock)obj6).MinuteHandImage))
					{
						num27++;
					}
					if (!string.IsNullOrEmpty(((FaceWidgetAnalogClock)obj6).SecondHandImage))
					{
						num27++;
					}
					return num27;
				}
				return 0;
			});
			int num4 = num3 * 16;
			uint num5 = baseOffset + (uint)num2;
			num2 += num4;
			BinaryExtender.SetDWord(data, GetOffsetFaceEntryBase(faceIndex) + 8, num, 0u);
			BinaryExtender.SetDWord(data, GetOffsetFaceEntryBase(faceIndex) + 12, baseOffset, 0u);
			BinaryExtender.SetDWord(data, GetOffsetFaceEntryBase(faceIndex) + 12 + 8, num5, 0u);
			BinaryExtender.SetDWord(data, GetOffsetFaceEntryBase(faceIndex) + 8 + 16, num3, 0u);
			BinaryExtender.SetDWord(data, GetOffsetFaceEntryBase(faceIndex) + 12 + 16, num5, 0u);
			int num6 = (from s in face.Screen.Widgets.Select(delegate(FaceWidget w)
				{
					if (w is FaceWidgetImageList)
					{
						return ((FaceWidgetImageList)((w is FaceWidgetImageList) ? w : null)).BitmapListHashCode;
					}
					return (w is FaceWidgetDigitalNum) ? ((FaceWidgetDigitalNum)((w is FaceWidgetDigitalNum) ? w : null)).BitmapListHashCode : 0;
				})
				where s != 0
				select s).ToArray().Distinct().Count();
			int num7 = num6 * 16;
			uint num8 = num5 + (uint)num4;
			num2 += num7;
			BinaryExtender.SetDWord(data, GetOffsetFaceEntryBase(faceIndex) + 8 + 24, num6, 0u);
			BinaryExtender.SetDWord(data, GetOffsetFaceEntryBase(faceIndex) + 12 + 24, num8, 0u);
			int num9 = face.Screen.Widgets.Sum((FaceWidget w) => (w is FaceWidgetImageList && w.IsAnimation) ? 1 : 0);
			int num10 = num9 * 16;
			uint num11 = num8 + (uint)num7;
			num2 += num10;
			BinaryExtender.SetDWord(data, GetOffsetFaceEntryBase(faceIndex) + 8 + 32, num9, 0u);
			BinaryExtender.SetDWord(data, GetOffsetFaceEntryBase(faceIndex) + 12 + 32, num11, 0u);
			int num12 = ((face.Screen.Widgets.Sum(delegate(FaceWidget w)
			{
				FaceWidget obj3 = ((w is FaceWidgetContainer) ? w : null);
				return (obj3 != null && obj3.IsApp) ? 1 : 0;
			}) > 0) ? AppHelper.GetAppCount() : 0);
			int num13 = num12 * 16;
			uint num14 = num11 + (uint)num10;
			num2 += num13;
			BinaryExtender.SetDWord(data, GetOffsetFaceEntryBase(faceIndex) + 8 + 40, num12, 0u);
			BinaryExtender.SetDWord(data, GetOffsetFaceEntryBase(faceIndex) + 12 + 40, num14, 0u);
			int num15 = face.Screen.Widgets.Sum(delegate(FaceWidget w)
			{
				if (w is FaceWidgetImage)
				{
					return 0;
				}
				if (w is FaceWidgetImageList)
				{
					return (!w.IsAnimation) ? 1 : 0;
				}
				if (w is FaceWidgetAnalogClock)
				{
					int num24 = 0;
					FaceWidget obj = ((w is FaceWidgetAnalogClock) ? w : null);
					if (!string.IsNullOrEmpty(((FaceWidgetAnalogClock)obj).HourHandImage))
					{
						num24++;
					}
					if (!string.IsNullOrEmpty(((FaceWidgetAnalogClock)obj).MinuteHandImage))
					{
						num24++;
					}
					if (!string.IsNullOrEmpty(((FaceWidgetAnalogClock)obj).SecondHandImage))
					{
						num24++;
					}
					return num24;
				}
				FaceWidget obj2 = ((w is FaceWidgetContainer) ? w : null);
				return (obj2 == null || !obj2.IsApp) ? 1 : 0;
			});
			int num16 = num15 * 16;
			uint num17 = num14 + (uint)num13;
			num2 += num16;
			BinaryExtender.SetDWord(data, GetOffsetFaceEntryBase(faceIndex) + 12 + 48, num17, 0u);
			BinaryExtender.SetDWord(data, GetOffsetFaceEntryBase(faceIndex) + 8 + 56, num15, 0u);
			BinaryExtender.SetDWord(data, GetOffsetFaceEntryBase(faceIndex) + 12 + 56, num17, 0u);
			int num18 = face.Screen.Widgets.Sum((FaceWidget w) => 0);
			int num19 = num18 * 16;
			uint num20 = num17 + (uint)num16;
			num2 += num19;
			BinaryExtender.SetDWord(data, GetOffsetFaceEntryBase(faceIndex) + 8 + 64, num18, 0u);
			BinaryExtender.SetDWord(data, GetOffsetFaceEntryBase(faceIndex) + 12 + 64, num20, 0u);
			int num21 = face.Screen.Widgets.Sum((FaceWidget w) => (w is FaceWidgetImage) ? ((w.IsButton || w.IsApp) ? 1 : 0) : 0);
			int num22 = num21 * 16;
			uint num23 = num20 + (uint)num19;
			num2 += num22;
			BinaryExtender.SetDWord(data, GetOffsetFaceEntryBase(faceIndex) + 8 + 72, num21, 0u);
			BinaryExtender.SetDWord(data, GetOffsetFaceEntryBase(faceIndex) + 12 + 72, num23, 0u);
			return num2;
		}

		private static void SetupHeader(byte[] data, FaceProject face, bool hasAOD)
		{
			data[28] = (byte)faceCount;
			bool flag = faceCount - (hasAod ? 1 : 0) > 1;
			if (face.DeviceType == 7)
			{
				BinaryExtender.SetDWord(data, 16u, 2048, 0u);
				data[30] = (byte)(hasAOD ? 6u : 0u);
			}
			else if (((IEnumerable<WatchType>)(object)new WatchType[2]
			{
				(WatchType)3651,
				(WatchType)3652
			}).Contains((WatchType)face.DeviceType))
			{
				BinaryExtender.SetDWord(data, 16u, 2048, 0u);
				data[6] = 1;
				data[22] = 1;
				data[30] = (byte)((hasAOD ? 4u : 0u) | (flag ? 2u : 0u));
			}
			else
			{
				WatchType[] array = new WatchType[10]
				{
					(WatchType)4, (WatchType)9, (WatchType)11, (WatchType)367, (WatchType)365,
					(WatchType)465, (WatchType)366, (WatchType)466, (WatchType)362, (WatchType)462
				};
				if (((IEnumerable<WatchType>)(object)array).Contains((WatchType)face.DeviceType))
				{
					BinaryExtender.SetDWord(data, 16u, 2048, 0u);
					data[30] = (byte)((hasAOD ? 4u : 0u) | (flag ? 2u : 0u));
				}
				else if (face.DeviceType == 6)
				{
					BinaryExtender.SetDWord(data, 16u, 2048, 0u);
				}
			}
			data[28] = (byte)faceCount;
			BinaryExtender.SetByteArray(data, 104, Encoding.UTF8.GetBytes(face.Screen.Title));
		}

		private static uint GetOffsetFaceEntryBase(int index)
		{
			return (uint)(168 + index * 88);
		}

		private static uint GetOffsetFieldBase()
		{
			return (uint)(168 + faceCount * 88);
		}
	}
	internal class RW3ActivePacker
	{
		private const WatchType CurrentWatchType = (WatchType)12;

		private const int TotalWidgetCount = 68;

		private const int WidgetHeaderSize = 112;

		private static int offsetImageList = 7648;

		private static byte[] header = new byte[100]
		{
			0, 0, 6, 7, 0, 2, 0, 1, 0, 1,
			2, 1, 9, 0, 0, 0, 0, 2, 0, 1,
			1, 66, 0, 0, 0, 0, 0, 0, 0, 0,
			0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
			0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
			0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
			0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
			0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
			0, 100, 0, 0, 0, 36, 237, 0, 0, 136,
			237, 0, 0, 254, 120, 0, 0, 0, 0, 0
		};

		private static byte[] widgetsPropHeader;

		private static byte[] previewHeader;

		private static byte[] backHeader;

		private static Dictionary<int, (byte offset, byte mask, bool hasAlign, Func<int, FaceWidget, (byte[] header, byte[] data)> handler)> widgetHandlers;

		internal static WatchType Exec(string srcFile, string dstFile)
		{
			//IL_0051: Unknown result type (might be due to invalid IL or missing references)
			PathHelper.SetRootPath(Path.GetDirectoryName(srcFile));
			if (!Directory.Exists(PathHelper.PathImages))
			{
				throw new Exception("images path is not found");
			}
			FaceProject val = FaceProject.Deserialize(Namespace.Prepare(File.ReadAllText(srcFile)));
			byte[] data = header;
			SetupHeader(data, val);
			ProcessWidgets(ref data, val);
			ProcessPreviewBackground(ref data, val);
			uint num = new Crc32a(false).Get<byte>((IEnumerable<byte>)data);
			data = BinaryExtender.AppendZero(data, 4);
			BinaryExtender.SetDWord(data, data.Length - 4, num, 0u);
			File.WriteAllBytes(dstFile, data);
			return (WatchType)val.DeviceType;
		}

		private static (byte[], byte[]) BuildImage(int index, FaceWidget widget)
		{
			byte[] array = new byte[112];
			int num = 0;
			FaceWidgetImage val = (FaceWidgetImage)(object)((widget is FaceWidgetImage) ? widget : null);
			if (val == null)
			{
				throw new Exception($"Failed to build image {index:X2}");
			}
			string text = PathHelper.PathImages + "/" + val.Bitmap;
			if (!File.Exists(text))
			{
				throw new Exception("background file is missing");
			}
			array[num++] = (byte)index;
			BinaryExtender.SetWord(array, num, ((FaceWidget)val).X, 0u);
			BinaryExtender.SetWord(array, num + 2, ((FaceWidget)val).Y, 0u);
			BinaryExtender.SetWord(array, num + 4, ((FaceWidget)val).Width, 0u);
			BinaryExtender.SetWord(array, num + 6, ((FaceWidget)val).Height, 0u);
			array[num + 8] = 1;
			array[num + 9] = 0;
			BinaryExtender.SetDWord(array, num + 10, offsetImageList, 0u);
			int width;
			int height;
			byte[] bitmapFromPng = MagikHelper.GetBitmapFromPng((WatchType)12, text, 0, out width, out height);
			byte[] array2 = ImageCompressFactory.GetCompressor((WatchType)12, false, false, false).Compress(bitmapFromPng, width, height, 0u);
			BinaryExtender.SetDWord(array, num + 10 + 4, array2.Length, 0u);
			offsetImageList += BinaryExtender.GetDWordAligned(array2.Length);
			return (array, array2);
		}

		private static (byte[], byte[]) BuildImageList(int index, FaceWidget widget)
		{
			byte[] array = new byte[112];
			int num = 0;
			byte[] array2 = null;
			array[0] = (byte)index;
			FaceWidgetDigitalNum val = (FaceWidgetDigitalNum)(object)((widget is FaceWidgetDigitalNum) ? widget : null);
			FaceWidgetImageList val2 = (FaceWidgetImageList)(object)((widget is FaceWidgetImageList) ? widget : null);
			FaceWidgetImage val3 = (FaceWidgetImage)(object)((widget is FaceWidgetImage) ? widget : null);
			if (val == null && val2 == null && val3 == null)
			{
				throw new Exception($"Failed to build image {index:X2}");
			}
			string[] array3 = new string[0];
			if (val == null)
			{
				array3 = ((val2 == null) ? new string[1] { val3.Bitmap } : val2.BitmapList.Split(new char[1] { '|' }));
			}
			else
			{
				array3 = val.BitmapList.Split(new char[1] { '|' });
				string[] array4 = new string[array3.Length - 1];
				Array.Copy(array3, array4, array3.Length - 1);
				array3 = array4;
			}
			if (array3.Length > 255)
			{
				throw new Exception("image list can't be greather than 255");
			}
			byte b = (byte)array3.Length;
			array[num++] = (byte)index;
			BinaryExtender.SetWord(array, num, widget.X, 0u);
			BinaryExtender.SetWord(array, num + 2, widget.Y, 0u);
			array[num + 8] = b;
			BinaryExtender.SetDWord(array, num + 10, offsetImageList, 0u);
			if (val2 != null)
			{
				array3 = array3.Select((string s) => s.Split(new char[1] { ':' })[1]).ToArray();
			}
			array3 = array3.Select((string s) => PathHelper.PathImages + "/" + s).ToArray();
			int width;
			int height;
			byte[] bmpData = MagikHelper.GetBitmapFromPngList((WatchType)12, array3, 0, out width, out height);
			BinaryExtender.SetWord(array, num + 4, width, 0u);
			BinaryExtender.SetWord(array, num + 6, height, 0u);
			uint[] array5 = (from i in Enumerable.Range(0, bmpData.Length / 4)
				select BitConverter.ToUInt32(bmpData, i * 4) into c
				select c & 0xFFFFFFu).Distinct().Except(new uint[1]).ToArray();
			uint num2 = 0u;
			byte b2 = 0;
			if (array5.Count() == 1)
			{
				num2 = array5[0];
				b2 = 3;
			}
			if (widget.HasColor)
			{
				num2 = widget.GetColor();
				b2 = 3;
				if (array5.Count() > 1)
				{
					MagikHelper.ConvertImagesToMonoColor(array3);
					bmpData = MagikHelper.GetBitmapFromPngList((WatchType)12, array3, 0, out width, out height);
				}
			}
			array[num + 9] = b2;
			IDataCompressor compressor = ImageCompressFactory.GetCompressor((WatchType)12, false, false, false);
			if (b2 == 3)
			{
				array2 = compressor.Compress(bmpData, width, height, (uint)((offsetImageList << 8) | b2));
				RW3ActiveImageInfo imageInfo = RW3ActiveImageHelper.GetImageInfo(bmpData, width, height, b2 == 3);
				BinaryExtender.SetWord(array, num + 4, width, 0u);
				BinaryExtender.SetWord(array, num + 6, height, 0u);
				BinaryExtender.SetDWord(array, num + 10 + 4, imageInfo.ImageHeaderItemSize, 0u);
				if (b2 == 3)
				{
					BinaryExtender.SetDWord(array, num + 105, num2, 1u);
				}
				offsetImageList += BinaryExtender.GetDWordAligned(array2.Length);
			}
			else
			{
				int chunkSize = bmpData.Length / (int)b;
				int num3 = 0;
				array2 = Array.Empty<byte>();
				foreach (byte[] item in from i in Enumerable.Range(0, (bmpData.Length + chunkSize - 1) / chunkSize)
					select bmpData.Skip(i * chunkSize).Take(chunkSize).ToArray())
				{
					byte[] array6 = compressor.Compress(item, width, height, 0u);
					BinaryExtender.SetDWord(array, num + 10 + 8 * num3, offsetImageList, 0u);
					BinaryExtender.SetDWord(array, num + 10 + 8 * num3 + 4, array6.Length, 0u);
					num3++;
					offsetImageList += BinaryExtender.GetDWordAligned(array6.Length);
					int num4 = array2.Length;
					array2 = BinaryExtender.AppendZero(array2, BinaryExtender.GetDWordAligned(array6.Length));
					BinaryExtender.SetByteArray(array2, num4, array6);
				}
			}
			return (array, array2);
		}

		private static void ProcessWidgets(ref byte[] data, FaceProject face)
		{
			byte[] array = widgetsPropHeader;
			byte[] array2 = new byte[7616];
			for (int i = 0; i < 68; i++)
			{
				array2[i * 112] = (byte)(i + 3);
			}
			int num = array.Length;
			Array.Resize(ref array, BinaryExtender.GetDWordAligned(num + array2.Length));
			BinaryExtender.SetByteArray(array, num, array2);
			offsetImageList = array.Length;
			foreach (FaceWidget item in face.Screen.Widgets.Skip(1))
			{
				string rW3AIndex = item.RW3AIndex;
				if (string.IsNullOrWhiteSpace(rW3AIndex))
				{
					continue;
				}
				int num2 = int.Parse(rW3AIndex, NumberStyles.HexNumber);
				if (!widgetHandlers.ContainsKey(num2))
				{
					continue;
				}
				array[widgetHandlers[num2].offset] |= widgetHandlers[num2].mask;
				if (widgetHandlers[num2].hasAlign)
				{
					FaceWidgetDigitalNum val = (FaceWidgetDigitalNum)(object)((item is FaceWidgetDigitalNum) ? item : null);
					if (val != null)
					{
						byte b = (byte)((val.Alignment == 0) ? 1u : ((val.Alignment == 1) ? 2u : 0u));
						if (val.Blanking == 0)
						{
							b = 0;
						}
						array[widgetHandlers[num2].offset - 1] |= b;
					}
				}
				(byte[], byte[]) tuple = widgetHandlers[num2].handler(num2, item);
				BinaryExtender.SetByteArray(array, widgetsPropHeader.Length + (num2 - 3) * 112, tuple.Item1);
				num = array.Length;
				Array.Resize(ref array, num + BinaryExtender.GetDWordAligned(tuple.Item2.Length));
				BinaryExtender.SetByteArray(array, num, tuple.Item2);
			}
			BinaryExtender.SetDWord(data, 85, array.Length, 0u);
			num = data.Length;
			Array.Resize(ref data, num + array.Length);
			BinaryExtender.SetByteArray(data, num, array);
		}

		private static void ProcessPreviewBackground(ref byte[] data, FaceProject face)
		{
			//IL_0045: Unknown result type (might be due to invalid IL or missing references)
			//IL_004c: Invalid comparison between Unknown and I4
			string text = PathHelper.PathImages + "/" + face.Screen.Bitmap;
			if (!File.Exists(text))
			{
				throw new Exception("preview file is missing");
			}
			byte[] bitmapFromPng = MagikHelper.GetBitmapFromPng((WatchType)12, text, 0, out var width, out var height);
			byte[] array = previewHeader;
			if ((int)WatchDetector.GetWatchType(width, height) != 12)
			{
				(int, int) watchPreviewSize = WatchDetector.GetWatchPreviewSize((WatchType)12);
				if (width != watchPreviewSize.Item1 || height != watchPreviewSize.Item2)
				{
					throw new Exception($"Preview has wrong size: {width}x{height}, expected: {watchPreviewSize.Item1}x{watchPreviewSize.Item2}");
				}
			}
			MagikHelper.ApplyPreviewMask((WatchType)12, text);
			bitmapFromPng = MagikHelper.GetBitmapFromPng((WatchType)12, text, 0, out width, out height);
			IDataCompressor compressor = ImageCompressFactory.GetCompressor((WatchType)12, false, false, false);
			byte[] array2 = compressor.Compress(bitmapFromPng, width, height, 0u);
			FaceWidget obj = face.Screen.Widgets[0];
			FaceWidgetImage val = (FaceWidgetImage)(object)((obj is FaceWidgetImage) ? obj : null);
			if (val == null || ((FaceWidget)val).Shape != 30)
			{
				throw new Exception("First item must be a background image");
			}
			text = PathHelper.PathImages + "/" + val.Bitmap;
			if (!File.Exists(text))
			{
				throw new Exception("background file is missing");
			}
			bitmapFromPng = MagikHelper.GetBitmapFromPng((WatchType)12, text, 0, out width, out height);
			byte[] array3 = compressor.Compress(bitmapFromPng, width, height, 0u);
			int num = array.Length;
			array = BinaryExtender.AppendZero(array, backHeader.Length);
			BinaryExtender.SetByteArray(array, num, backHeader);
			BinaryExtender.SetDWord(array, 15, array2.Length, 0u);
			int dWordAligned = BinaryExtender.GetDWordAligned(array2.Length + array.Length);
			BinaryExtender.SetDWord(array, 123, dWordAligned, 0u);
			BinaryExtender.SetDWord(array, 127, array3.Length, 0u);
			num = array.Length;
			array = BinaryExtender.AppendZero(array, BinaryExtender.GetDWordAligned(array2.Length));
			BinaryExtender.SetByteArray(array, num, array2);
			num = array.Length;
			array = BinaryExtender.AppendZero(array, BinaryExtender.GetDWordAligned(array3.Length));
			BinaryExtender.SetByteArray(array, num, array3);
			BinaryExtender.SetDWord(data, 89, data.Length, 0u);
			BinaryExtender.SetDWord(data, 93, array.Length, 0u);
			num = data.Length;
			data = BinaryExtender.AppendZero(data, array.Length);
			BinaryExtender.SetByteArray(data, num, array);
		}

		private static void SetupHeader(byte[] data, FaceProject face)
		{
			if (face.Screen.Title.Length > 58)
			{
				throw new Exception("Title too long");
			}
			int num = 20;
			data[num] = (byte)face.Screen.Title.Length;
			BinaryExtender.SetByteArray(data, num + 1, Encoding.UTF8.GetBytes(face.Screen.Title));
		}

		static RW3ActivePacker()
		{
			byte[] array = new byte[30];
			array[0] = 3;
			widgetsPropHeader = array;
			previewHeader = new byte[112]
			{
				1, 42, 0, 38, 0, 156, 0, 182, 0, 1,
				0, 224, 0, 0, 0, 107, 200, 0, 0, 0,
				0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
				0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
				0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
				0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
				0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
				0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
				0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
				0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
				0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
				0, 0
			};
			backHeader = new byte[112]
			{
				2, 0, 0, 0, 0, 240, 0, 24, 1, 1,
				0, 76, 201, 0, 0, 156, 166, 1, 0, 0,
				0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
				0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
				0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
				0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
				0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
				0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
				0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
				0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
				0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
				0, 0
			};
			widgetHandlers = new Dictionary<int, (byte, byte, bool, Func<int, FaceWidget, (byte[], byte[])>)>
			{
				{
					4,
					(4, 2, false, BuildImageList)
				},
				{
					5,
					(4, 16, false, BuildImageList)
				},
				{
					6,
					(4, 8, false, BuildImageList)
				},
				{
					7,
					(4, 4, false, BuildImageList)
				},
				{
					9,
					(4, 64, true, BuildImageList)
				},
				{
					10,
					(4, 128, false, BuildImageList)
				},
				{
					13,
					(8, 8, true, BuildImageList)
				},
				{
					14,
					(8, 4, false, BuildImageList)
				},
				{
					15,
					(8, 2, true, BuildImageList)
				},
				{
					16,
					(8, 64, false, BuildImageList)
				},
				{
					17,
					(8, 32, false, BuildImageList)
				},
				{
					18,
					(8, 16, false, BuildImageList)
				},
				{
					19,
					(8, 128, false, BuildImageList)
				},
				{
					20,
					(9, 2, false, BuildImageList)
				},
				{
					21,
					(9, 1, false, BuildImageList)
				},
				{
					24,
					(12, 2, false, BuildImageList)
				},
				{
					25,
					(12, 64, false, BuildImageList)
				},
				{
					26,
					(12, 32, false, BuildImageList)
				},
				{
					27,
					(12, 16, false, BuildImageList)
				},
				{
					28,
					(12, 32, true, BuildImageList)
				},
				{
					35,
					(16, 2, false, BuildImageList)
				},
				{
					36,
					(16, 0, false, BuildImageList)
				},
				{
					37,
					(16, 0, false, BuildImageList)
				},
				{
					38,
					(16, 0, false, BuildImageList)
				},
				{
					39,
					(16, 32, true, BuildImageList)
				},
				{
					49,
					(20, 32, true, BuildImageList)
				},
				{
					50,
					(20, 16, false, BuildImageList)
				},
				{
					51,
					(20, 0, false, BuildImageList)
				},
				{
					52,
					(20, 0, false, BuildImageList)
				},
				{
					53,
					(20, 0, false, BuildImageList)
				},
				{
					56,
					(22, 16, true, BuildImageList)
				},
				{
					57,
					(22, 8, true, BuildImageList)
				},
				{
					58,
					(22, 4, false, BuildImageList)
				},
				{
					59,
					(22, 2, true, BuildImageList)
				},
				{
					60,
					(22, 1, true, BuildImageList)
				},
				{
					61,
					(22, 32, false, BuildImageList)
				},
				{
					62,
					(22, 128, true, BuildImageList)
				},
				{
					63,
					(22, 64, true, BuildImageList)
				}
			};
		}
	}
}
namespace MiWatchCompiler.Helpers
{
	public class BmpHelper
	{
		private static byte[] headerRgb565 = new byte[122]
		{
			66, 77, 246, 220, 2, 0, 0, 0, 0, 0,
			122, 0, 0, 0, 108, 0, 0, 0, 3, 1,
			0, 0, 181, 0, 0, 0, 1, 0, 16, 0,
			3, 0, 0, 0, 124, 220, 2, 0, 196, 14,
			0, 0, 196, 14, 0, 0, 0, 0, 0, 0,
			0, 0, 0, 0, 0, 248, 0, 0, 224, 7,
			0, 0, 31, 0, 0, 0, 0, 0, 0, 0,
			66, 71, 82, 115, 0, 0, 0, 0, 0, 0,
			0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
			0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
			0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
			0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
			0, 0
		};

		private static byte[] headerARgb32 = new byte[122]
		{
			66, 77, 246, 220, 2, 0, 0, 0, 0, 0,
			122, 0, 0, 0, 108, 0, 0, 0, 3, 1,
			0, 0, 181, 0, 0, 0, 1, 0, 32, 0,
			3, 0, 0, 0, 124, 220, 2, 0, 196, 14,
			0, 0, 196, 14, 0, 0, 0, 0, 0, 0,
			0, 0, 0, 0, 255, 0, 0, 0, 0, 255,
			0, 0, 0, 0, 255, 0, 0, 0, 0, 255,
			66, 71, 82, 115, 0, 0, 0, 0, 0, 0,
			0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
			0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
			0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
			0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
			0, 0
		};

		private static byte[] headerARgb32_GTR = new byte[122]
		{
			66, 77, 246, 220, 2, 0, 0, 0, 0, 0,
			122, 0, 0, 0, 108, 0, 0, 0, 3, 1,
			0, 0, 181, 0, 0, 0, 1, 0, 32, 0,
			3, 0, 0, 0, 124, 220, 2, 0, 196, 14,
			0, 0, 196, 14, 0, 0, 0, 0, 0, 0,
			0, 0, 0, 0, 0, 0, 255, 0, 0, 255,
			0, 0, 255, 0, 0, 0, 0, 0, 0, 255,
			66, 71, 82, 115, 0, 0, 0, 0, 0, 0,
			0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
			0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
			0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
			0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
			0, 0
		};

		private static byte[] headerIndex8 = new byte[1078]
		{
			66, 77, 86, 52, 0, 0, 0, 0, 0, 0,
			54, 4, 0, 0, 40, 0, 0, 0, 110, 0,
			0, 0, 110, 0, 0, 0, 1, 0, 8, 0,
			0, 0, 0, 0, 0, 0, 0, 0, 196, 14,
			0, 0, 196, 14, 0, 0, 0, 1, 0, 0,
			0, 1, 0, 0, 1, 1, 1, 255, 4, 4,
			3, 255, 5, 5, 5, 255, 7, 8, 7, 255,
			8, 8, 7, 255, 8, 7, 8, 255, 7, 8,
			8, 255, 9, 9, 9, 255, 12, 11, 11, 255,
			11, 12, 11, 255, 12, 12, 11, 255, 11, 11,
			12, 255, 12, 11, 12, 255, 11, 12, 12, 255,
			13, 13, 13, 255, 16, 14, 15, 255, 14, 16,
			14, 255, 15, 14, 16, 255, 15, 17, 16, 255,
			17, 17, 17, 255, 20, 19, 19, 255, 19, 20,
			19, 255, 20, 20, 19, 255, 20, 19, 20, 255,
			19, 20, 20, 255, 21, 21, 21, 255, 23, 24,
			23, 255, 24, 24, 23, 255, 23, 23, 24, 255,
			24, 23, 24, 255, 23, 24, 24, 255, 25, 25,
			25, 255, 28, 26, 27, 255, 27, 28, 27, 255,
			27, 27, 28, 255, 28, 27, 28, 255, 27, 28,
			28, 255, 29, 29, 29, 255, 31, 32, 30, 255,
			32, 32, 31, 255, 32, 31, 32, 255, 31, 32,
			32, 255, 33, 33, 33, 255, 36, 35, 35, 255,
			35, 36, 35, 255, 36, 36, 35, 255, 36, 35,
			36, 255, 35, 36, 36, 255, 37, 37, 37, 255,
			40, 39, 39, 255, 39, 40, 39, 255, 40, 40,
			39, 255, 39, 39, 40, 255, 40, 38, 40, 255,
			39, 40, 40, 255, 41, 41, 41, 255, 44, 42,
			42, 255, 43, 44, 43, 255, 44, 44, 43, 255,
			43, 43, 44, 255, 44, 43, 44, 255, 43, 44,
			44, 255, 45, 45, 45, 255, 48, 47, 47, 255,
			47, 48, 47, 255, 48, 48, 47, 255, 46, 46,
			48, 255, 48, 46, 48, 255, 47, 48, 48, 255,
			49, 49, 49, 255, 52, 51, 51, 255, 51, 52,
			51, 255, 52, 52, 51, 255, 51, 51, 52, 255,
			52, 50, 52, 255, 51, 52, 52, 255, 53, 53,
			53, 255, 56, 54, 55, 255, 54, 56, 55, 255,
			56, 56, 55, 255, 55, 55, 56, 255, 56, 54,
			56, 255, 55, 56, 56, 255, 57, 57, 57, 255,
			60, 58, 59, 255, 58, 60, 58, 255, 60, 60,
			59, 255, 59, 59, 60, 255, 60, 59, 60, 255,
			61, 61, 61, 255, 64, 62, 63, 255, 62, 64,
			63, 255, 64, 64, 63, 255, 63, 62, 64, 255,
			64, 63, 64, 255, 63, 64, 64, 255, 67, 67,
			67, 255, 72, 70, 71, 255, 71, 72, 71, 255,
			72, 72, 71, 255, 71, 70, 72, 255, 73, 71,
			73, 255, 71, 72, 72, 255, 75, 75, 75, 255,
			80, 78, 79, 255, 79, 80, 78, 255, 80, 80,
			79, 255, 78, 78, 80, 255, 80, 79, 80, 255,
			79, 80, 80, 255, 83, 83, 83, 255, 88, 86,
			86, 255, 86, 88, 86, 255, 88, 88, 87, 255,
			87, 86, 88, 255, 88, 87, 88, 255, 87, 88,
			88, 255, 91, 91, 91, 255, 96, 94, 95, 255,
			95, 96, 95, 255, 96, 96, 95, 255, 95, 94,
			96, 255, 96, 95, 96, 255, 95, 96, 96, 255,
			99, 99, 99, 255, 104, 102, 102, 255, 102, 104,
			102, 255, 104, 104, 103, 255, 103, 102, 104, 255,
			104, 103, 104, 255, 103, 104, 104, 255, 107, 107,
			107, 255, 112, 110, 111, 255, 110, 112, 110, 255,
			112, 112, 111, 255, 110, 110, 112, 255, 112, 110,
			112, 255, 111, 112, 112, 255, 115, 115, 115, 255,
			120, 119, 118, 255, 118, 120, 119, 255, 120, 120,
			119, 255, 118, 118, 120, 255, 120, 119, 120, 255,
			119, 120, 120, 255, 123, 123, 123, 255, 128, 127,
			127, 255, 127, 128, 127, 255, 128, 128, 127, 255,
			126, 127, 128, 255, 128, 127, 128, 255, 126, 128,
			128, 255, 131, 131, 131, 255, 136, 134, 134, 255,
			135, 136, 134, 255, 136, 136, 135, 255, 134, 135,
			136, 255, 136, 135, 136, 255, 135, 136, 136, 255,
			139, 139, 139, 255, 144, 142, 142, 255, 143, 144,
			142, 255, 144, 144, 143, 255, 143, 142, 144, 255,
			144, 142, 144, 255, 143, 144, 144, 255, 147, 147,
			147, 255, 152, 151, 151, 255, 150, 152, 150, 255,
			152, 152, 151, 255, 150, 150, 152, 255, 152, 151,
			152, 255, 151, 152, 152, 255, 155, 155, 155, 255,
			160, 158, 158, 255, 158, 160, 158, 255, 160, 160,
			159, 255, 158, 158, 160, 255, 160, 159, 160, 255,
			159, 160, 160, 255, 163, 163, 163, 255, 168, 166,
			167, 255, 166, 168, 166, 255, 168, 168, 167, 255,
			167, 167, 168, 255, 168, 167, 168, 255, 166, 168,
			168, 255, 171, 171, 171, 255, 176, 175, 174, 255,
			174, 176, 174, 255, 176, 176, 175, 255, 175, 174,
			176, 255, 176, 175, 176, 255, 175, 176, 176, 255,
			179, 179, 179, 255, 184, 182, 182, 255, 183, 184,
			183, 255, 184, 184, 183, 255, 183, 182, 184, 255,
			184, 183, 184, 255, 183, 184, 184, 255, 187, 187,
			187, 255, 192, 191, 190, 255, 190, 192, 190, 255,
			192, 192, 191, 255, 191, 190, 192, 255, 192, 190,
			192, 255, 191, 192, 192, 255, 195, 195, 195, 255,
			200, 198, 199, 255, 199, 200, 199, 255, 200, 200,
			199, 255, 198, 199, 200, 255, 200, 199, 200, 255,
			199, 200, 200, 255, 203, 203, 203, 255, 207, 208,
			207, 255, 208, 208, 207, 255, 207, 207, 208, 255,
			208, 207, 208, 255, 207, 208, 208, 255, 211, 211,
			211, 255, 216, 215, 215, 255, 215, 216, 214, 255,
			216, 216, 215, 255, 215, 214, 216, 255, 216, 214,
			216, 255, 215, 216, 216, 255, 219, 219, 219, 255,
			224, 223, 223, 255, 223, 224, 223, 255, 224, 224,
			223, 255, 223, 223, 224, 255, 224, 223, 224, 255,
			223, 224, 224, 255, 227, 227, 227, 255, 232, 230,
			231, 255, 231, 232, 230, 255, 230, 231, 232, 255,
			232, 231, 232, 255, 235, 235, 235, 255, 240, 239,
			239, 255, 239, 240, 239, 255, 240, 240, 239, 255,
			239, 239, 240, 255, 240, 239, 240, 255, 239, 240,
			240, 255, 243, 243, 243, 255, 246, 248, 246, 255,
			248, 248, 247, 255, 248, 246, 248, 255, 252, 252,
			252, 255, 0, 0, 0, 255, 0, 0, 0, 255,
			0, 0, 0, 255, 0, 0, 0, 255
		};

		private static byte[] headerIndex8v2 = new byte[54]
		{
			66, 77, 86, 52, 0, 0, 0, 0, 0, 0,
			54, 4, 0, 0, 40, 0, 0, 0, 110, 0,
			0, 0, 110, 0, 0, 0, 1, 0, 8, 0,
			0, 0, 0, 0, 0, 0, 0, 0, 196, 14,
			0, 0, 196, 14, 0, 0, 0, 1, 0, 0,
			0, 1, 0, 0
		};

		public static byte[] ConvertToBmp(byte[] data, int width, int height, int type, byte[] clut = null)
		{
			int num = data.Length;
			byte[] array = headerRgb565;
			array = type switch
			{
				2 => headerIndex8, 
				1 => headerARgb32, 
				_ => headerRgb565, 
			};
			if (type == 0)
			{
				data = AlignRowData(data, width, height, type);
			}
			num = data.Length;
			data = FlipImageData(data, width, height, type);
			data = array.Concat(data).ToArray();
			int num2 = data.Length;
			BinaryExtender.SetDWord(data, 2, (uint)num2, 0u);
			if (type == 2)
			{
				BinaryExtender.SetByteArray(data, 54, clut);
			}
			else
			{
				BinaryExtender.SetDWord(data, 34, (uint)num, 0u);
			}
			BinaryExtender.SetDWord(data, 18, (uint)width, 0u);
			BinaryExtender.SetDWord(data, 22, (uint)height, 0u);
			return data;
		}

		public static byte[] ConvertToBmpGTR(byte[] data, int width, int height, int type, byte[] clut = null)
		{
			int num = data.Length;
			byte[] array = headerRgb565;
			array = type switch
			{
				4 => headerARgb32_GTR, 
				3 => headerRgb565, 
				2 => headerRgb565, 
				1 => headerIndex8, 
				_ => headerRgb565, 
			};
			int dstWidth = 0;
			if (type != 4)
			{
				data = AlignRowData(data, width, height, type, out dstWidth);
			}
			else
			{
				dstWidth = width;
			}
			num = data.Length;
			width = dstWidth;
			data = FlipImageData(data, width, height, type);
			data = array.Concat(data).ToArray();
			int num2 = data.Length;
			BinaryExtender.SetDWord(data, 2, (uint)num2, 0u);
			if (type == 1)
			{
				BinaryExtender.SetByteArray(data, 54, clut);
			}
			else
			{
				BinaryExtender.SetDWord(data, 34, (uint)num, 0u);
			}
			BinaryExtender.SetDWord(data, 18, (uint)width, 0u);
			BinaryExtender.SetDWord(data, 22, (uint)height, 0u);
			return data;
		}

		internal static byte[] ConvertToBmpGTRv2(byte[] data, int width, int height, int type)
		{
			int num = data.Length;
			byte[] array = headerIndex8v2;
			array = type switch
			{
				4 => headerARgb32_GTR, 
				2 => headerRgb565, 
				_ => headerIndex8v2, 
			};
			int num2 = 256;
			if (type == 1)
			{
				byte b = 0;
				if (b != 0)
				{
					num2 = b;
				}
				int count = num2 << 2;
				byte[] second = data.Take(count).ToArray();
				byte[] src = data.Skip(count).ToArray();
				int dstWidth = 0;
				if (type != 4)
				{
					src = AlignRowData(src, width, height, type, out dstWidth);
				}
				else
				{
					dstWidth = width;
				}
				num = data.Length;
				width = dstWidth;
				src = FlipImageData(src, width, height, 1);
				data = array.Concat(second).Concat(src).ToArray();
			}
			else
			{
				data = FlipImageData(data, width, height, type);
				data = array.Concat(data).ToArray();
			}
			BinaryExtender.SetDWord(data, 2, (uint)data.Length, 0u);
			BinaryExtender.SetDWord(data, 18, (uint)width, 0u);
			BinaryExtender.SetDWord(data, 22, (uint)height, 0u);
			if (type == 1)
			{
				BinaryExtender.SetDWord(data, 46, (uint)num2, 0u);
				BinaryExtender.SetDWord(data, 50, (uint)num2, 0u);
			}
			else
			{
				BinaryExtender.SetDWord(data, 34, (uint)num, 0u);
			}
			return data;
		}

		private static byte[] AlignRowData(byte[] src, int width, int height, int type)
		{
			uint num = 2u;
			if (type == 1)
			{
				num = 4u;
			}
			if (type == 2)
			{
				num = 1u;
			}
			uint num2 = (uint)width * num;
			uint num3 = (uint)(width + width % 2) * num;
			byte[] array = new byte[num3 * height];
			uint num4 = 0u;
			for (int i = 0; i < height; i++)
			{
				BinaryExtender.SetByteArray(array, (int)(i * num3), BinaryExtender.GetByteArray(src, num4, num2));
				num4 += num2;
			}
			return array;
		}

		private static byte[] AlignRowData(byte[] src, int width, int height, int type, out int dstWidth)
		{
			uint num = (uint)(width * type);
			dstWidth = BinaryExtender.GetDWordAligned(width);
			uint num2 = (uint)(dstWidth * type);
			if (num == num2)
			{
				return src;
			}
			byte[] array = new byte[num2 * height];
			uint num3 = 0u;
			for (int i = 0; i < height; i++)
			{
				BinaryExtender.SetByteArray(array, (int)(i * num2), BinaryExtender.GetByteArray(src, num3, num));
				num3 += num;
			}
			return array;
		}

		private static byte[] FlipImageData(byte[] src, int width, int height, int type)
		{
			uint num = (uint)(width * type);
			byte[] array = new byte[src.Length];
			uint num2 = (uint)src.Length - num;
			for (int i = 0; i < height; i++)
			{
				BinaryExtender.SetByteArray(array, (int)(i * num), BinaryExtender.GetByteArray(src, num2, num));
				num2 -= num;
			}
			return array;
		}

		internal static byte[] UncompressRLE(byte[] data, int destLen)
		{
			uint num = 0u;
			int num2 = 0;
			byte[] array = null;
			byte[] array2 = new byte[destLen];
			try
			{
				while (true)
				{
					byte b = data[num];
					num++;
					if (b == byte.MaxValue)
					{
						break;
					}
					byte b2 = 0;
					if ((b & 0x80) == 128)
					{
						b2 = (byte)(b & 0x7Fu);
						array = BinaryExtender.GetByteArray(data, num, 4);
						for (int i = 0; i <= b2; i++)
						{
							BinaryExtender.SetByteArray(array2, num2, array);
							num2 += 4;
						}
						num += 4;
					}
					else
					{
						b2 = b;
						for (int j = 0; j <= b2; j++)
						{
							array = BinaryExtender.GetByteArray(data, num, 4);
							BinaryExtender.SetByteArray(array2, num2, array);
							num2 += 4;
							num += 4;
						}
					}
					if (num >= data.Length)
					{
						return array2;
					}
				}
				return array2;
			}
			catch (Exception)
			{
				Debugger.Break();
				return array2;
			}
		}

		internal static byte[] UncompressRLEv20(byte[] data, int destLen)
		{
			uint num = 0u;
			int num2 = 0;
			byte b = 0;
			byte[] array = new byte[destLen];
			try
			{
				do
				{
					byte b2 = data[num];
					num++;
					byte b3 = 0;
					if ((b2 & 0x80) == 0)
					{
						if (num < data.Length)
						{
							b3 = (byte)(b2 & 0x7Fu);
							b = BinaryExtender.GetByte(data, num);
							for (int i = 0; i < b3; i++)
							{
								if (num2 >= array.Length)
								{
									break;
								}
								array[num2] = b;
								num2++;
							}
							num++;
							continue;
						}
						return array;
					}
					b3 = (byte)(b2 & 0x7Fu);
					for (int j = 0; j < b3; j++)
					{
						if (num2 >= array.Length)
						{
							break;
						}
						b = (array[num2] = BinaryExtender.GetByte(data, num));
						num2++;
						num++;
					}
				}
				while (num < data.Length);
				return array;
			}
			catch (Exception)
			{
				Debugger.Break();
				return array;
			}
		}

		internal static byte[] UncompressRLEv10(byte[] data, int destLen, byte recordSize = 4)
		{
			uint num = 0u;
			int num2 = 0;
			byte[] array = null;
			byte[] array2 = new byte[destLen];
			try
			{
				do
				{
					byte b = data[num];
					num++;
					byte b2 = 0;
					if ((b & 0x80) == 0)
					{
						if (num >= data.Length - recordSize)
						{
							return array2;
						}
						b2 = (byte)(b & 0x7Fu);
						array = BinaryExtender.GetByteArray(data, num, (int)recordSize);
						for (int i = 0; i < b2; i++)
						{
							BinaryExtender.SetByteArray(array2, num2, array);
							num2 += recordSize;
						}
						num += recordSize;
					}
					else
					{
						b2 = (byte)(b & 0x7Fu);
						for (int j = 0; j < b2; j++)
						{
							array = BinaryExtender.GetByteArray(data, num, (int)recordSize);
							BinaryExtender.SetByteArray(array2, num2, array);
							num2 += recordSize;
							num += recordSize;
						}
					}
				}
				while (num < data.Length);
				return array2;
			}
			catch (Exception)
			{
				Debugger.Break();
				return array2;
			}
		}

		internal static byte[] UncompressRLEv11(byte[] data, int destLen, byte recordSize = 4)
		{
			uint num = 0u;
			int num2 = 0;
			byte[] array = null;
			byte[] array2 = new byte[destLen];
			try
			{
				do
				{
					byte b = data[num];
					num++;
					byte b2 = 0;
					if ((b & 0x80) == 128)
					{
						if (num >= data.Length - recordSize)
						{
							return array2;
						}
						b2 = (byte)(b & 0x7Fu);
						array = BinaryExtender.GetByteArray(data, num, (int)recordSize);
						for (int i = 0; i <= b2; i++)
						{
							BinaryExtender.SetByteArray(array2, num2, array);
							num2 += recordSize;
						}
						num += recordSize;
					}
					else
					{
						b2 = (byte)(b & 0x7Fu);
						for (int j = 0; j <= b2; j++)
						{
							array = BinaryExtender.GetByteArray(data, num, (int)recordSize);
							BinaryExtender.SetByteArray(array2, num2, array);
							num2 += recordSize;
							num += recordSize;
						}
					}
				}
				while (num < data.Length);
				return array2;
			}
			catch (Exception)
			{
				Debugger.Break();
				return array2;
			}
		}
	}
	public class EnumerationHelper
	{
		private WatchType deviceType;

		private byte imageIndex;

		private byte imageListIndex;

		private byte widgetIndex;

		private byte appIndex;

		public EnumerationHelper(int deviceType)
		{
			//IL_0008: Unknown result type (might be due to invalid IL or missing references)
			this.deviceType = (WatchType)deviceType;
			imageIndex = 0;
			imageListIndex = 0;
			widgetIndex = 0;
			appIndex = 0;
		}

		public void ResetIndex()
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			//IL_0007: Unknown result type (might be due to invalid IL or missing references)
			//IL_000d: Invalid comparison between Unknown and I4
			//IL_000f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0012: Invalid comparison between Unknown and I4
			//IL_0014: Unknown result type (might be due to invalid IL or missing references)
			//IL_001a: Invalid comparison between Unknown and I4
			//IL_001e: Unknown result type (might be due to invalid IL or missing references)
			//IL_0024: Unknown result type (might be due to invalid IL or missing references)
			//IL_0026: Invalid comparison between Unknown and I4
			//IL_0028: Unknown result type (might be due to invalid IL or missing references)
			//IL_002e: Invalid comparison between Unknown and I4
			//IL_0030: Unknown result type (might be due to invalid IL or missing references)
			//IL_0036: Unknown result type (might be due to invalid IL or missing references)
			//IL_0038: Invalid comparison between Unknown and I4
			WatchType val = deviceType;
			if ((int)val <= 362)
			{
				if ((int)val == 11 || (int)val == 362)
				{
					return;
				}
			}
			else if ((int)val - 365 <= 2 || (int)val == 462 || (int)val - 465 <= 1)
			{
				return;
			}
			imageIndex = 0;
		}

		public byte GetImageIndex()
		{
			return imageIndex++;
		}

		public void ResetListIndex()
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			//IL_0007: Unknown result type (might be due to invalid IL or missing references)
			//IL_000d: Invalid comparison between Unknown and I4
			//IL_000f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0012: Invalid comparison between Unknown and I4
			//IL_0014: Unknown result type (might be due to invalid IL or missing references)
			//IL_001a: Invalid comparison between Unknown and I4
			//IL_001e: Unknown result type (might be due to invalid IL or missing references)
			//IL_0024: Unknown result type (might be due to invalid IL or missing references)
			//IL_0026: Invalid comparison between Unknown and I4
			//IL_0028: Unknown result type (might be due to invalid IL or missing references)
			//IL_002e: Invalid comparison between Unknown and I4
			//IL_0030: Unknown result type (might be due to invalid IL or missing references)
			//IL_0036: Unknown result type (might be due to invalid IL or missing references)
			//IL_0038: Invalid comparison between Unknown and I4
			WatchType val = deviceType;
			if ((int)val <= 362)
			{
				if ((int)val == 11 || (int)val == 362)
				{
					return;
				}
			}
			else if ((int)val - 365 <= 2 || (int)val == 462 || (int)val - 465 <= 1)
			{
				return;
			}
			imageListIndex = 0;
		}

		public byte GetImageListIndex()
		{
			return imageListIndex++;
		}

		public void ResetWidgetIndex()
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			//IL_0007: Unknown result type (might be due to invalid IL or missing references)
			//IL_000d: Invalid comparison between Unknown and I4
			//IL_000f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0012: Invalid comparison between Unknown and I4
			//IL_0014: Unknown result type (might be due to invalid IL or missing references)
			//IL_001a: Invalid comparison between Unknown and I4
			//IL_001e: Unknown result type (might be due to invalid IL or missing references)
			//IL_0024: Unknown result type (might be due to invalid IL or missing references)
			//IL_0026: Invalid comparison between Unknown and I4
			//IL_0028: Unknown result type (might be due to invalid IL or missing references)
			//IL_002e: Invalid comparison between Unknown and I4
			//IL_0030: Unknown result type (might be due to invalid IL or missing references)
			//IL_0036: Unknown result type (might be due to invalid IL or missing references)
			//IL_0038: Invalid comparison between Unknown and I4
			WatchType val = deviceType;
			if ((int)val <= 362)
			{
				if ((int)val == 11 || (int)val == 362)
				{
					return;
				}
			}
			else if ((int)val - 365 <= 2 || (int)val == 462 || (int)val - 465 <= 1)
			{
				return;
			}
			widgetIndex = 0;
		}

		public byte GetWidgetIndex()
		{
			return widgetIndex++;
		}

		public void ResetAppIndex()
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			//IL_0007: Unknown result type (might be due to invalid IL or missing references)
			//IL_000d: Invalid comparison between Unknown and I4
			//IL_000f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0012: Invalid comparison between Unknown and I4
			//IL_0014: Unknown result type (might be due to invalid IL or missing references)
			//IL_001a: Invalid comparison between Unknown and I4
			//IL_001e: Unknown result type (might be due to invalid IL or missing references)
			//IL_0024: Unknown result type (might be due to invalid IL or missing references)
			//IL_0026: Invalid comparison between Unknown and I4
			//IL_0028: Unknown result type (might be due to invalid IL or missing references)
			//IL_002e: Invalid comparison between Unknown and I4
			//IL_0030: Unknown result type (might be due to invalid IL or missing references)
			//IL_0036: Unknown result type (might be due to invalid IL or missing references)
			//IL_0038: Invalid comparison between Unknown and I4
			WatchType val = deviceType;
			if ((int)val <= 362)
			{
				if ((int)val == 11 || (int)val == 362)
				{
					return;
				}
			}
			else if ((int)val - 365 <= 2 || (int)val == 462 || (int)val - 465 <= 1)
			{
				return;
			}
			appIndex = 0;
		}

		public byte GetAppIndex()
		{
			return appIndex++;
		}
	}
	public class PreviewMask
	{
		public static byte[] RW3A = new byte[1192]
		{
			137, 80, 78, 71, 13, 10, 26, 10, 0, 0,
			0, 13, 73, 72, 68, 82, 0, 0, 0, 156,
			0, 0, 0, 182, 8, 4, 0, 0, 0, 134,
			134, 44, 150, 0, 0, 0, 32, 99, 72, 82,
			77, 0, 0, 122, 38, 0, 0, 128, 132, 0,
			0, 250, 0, 0, 0, 128, 232, 0, 0, 117,
			48, 0, 0, 234, 96, 0, 0, 58, 152, 0,
			0, 23, 112, 156, 186, 81, 60, 0, 0, 0,
			2, 98, 75, 71, 68, 0, 255, 135, 143, 204,
			191, 0, 0, 0, 9, 112, 72, 89, 115, 0,
			0, 14, 195, 0, 0, 14, 195, 1, 199, 111,
			168, 100, 0, 0, 0, 7, 116, 73, 77, 69,
			7, 232, 5, 22, 23, 57, 41, 222, 14, 20,
			95, 0, 0, 3, 82, 73, 68, 65, 84, 120,
			218, 237, 217, 193, 109, 226, 96, 16, 64, 225,
			193, 57, 32, 33, 249, 198, 157, 34, 82, 2,
			169, 33, 233, 100, 83, 131, 183, 19, 82, 195,
			82, 66, 138, 224, 206, 205, 90, 75, 28, 34,
			246, 224, 4, 236, 216, 24, 251, 173, 180, 94,
			195, 251, 110, 33, 16, 253, 60, 205, 4, 48,
			179, 99, 244, 87, 100, 249, 114, 177, 74, 215,
			3, 30, 50, 17, 249, 182, 216, 165, 251, 197,
			107, 255, 71, 204, 250, 133, 187, 221, 100, 85,
			67, 242, 245, 8, 87, 100, 31, 143, 183, 158,
			172, 42, 223, 62, 188, 95, 143, 119, 53, 220,
			97, 51, 127, 30, 251, 169, 252, 123, 135, 183,
			249, 75, 247, 61, 58, 195, 221, 219, 172, 85,
			93, 155, 187, 142, 112, 247, 57, 107, 181, 2,
			29, 115, 119, 33, 220, 61, 207, 90, 213, 229,
			185, 107, 13, 231, 172, 85, 181, 207, 93, 210,
			114, 71, 179, 213, 204, 159, 15, 155, 230, 173,
			141, 112, 102, 107, 106, 75, 247, 45, 156, 217,
			218, 53, 211, 213, 194, 21, 153, 217, 46, 153,
			63, 23, 89, 245, 231, 90, 184, 143, 199, 177,
			143, 247, 63, 171, 215, 169, 132, 59, 108, 124,
			3, 210, 37, 93, 87, 215, 245, 20, 206, 53,
			189, 174, 186, 174, 167, 112, 174, 105, 31, 231,
			74, 159, 225, 92, 211, 126, 206, 235, 154, 68,
			184, 166, 67, 124, 173, 107, 18, 225, 154, 14,
			83, 214, 74, 34, 138, 204, 53, 29, 34, 93,
			23, 89, 68, 18, 145, 47, 199, 62, 202, 212,
			228, 203, 136, 36, 98, 177, 26, 251, 32, 83,
			179, 88, 69, 204, 126, 103, 139, 31, 99, 31,
			100, 122, 138, 159, 137, 139, 74, 228, 203, 196,
			69, 37, 22, 171, 217, 113, 200, 55, 210, 58,
			73, 254, 254, 79, 220, 39, 195, 65, 134, 131,
			12, 7, 25, 14, 50, 28, 100, 56, 200, 112,
			144, 225, 32, 195, 65, 134, 131, 12, 7, 25,
			14, 50, 28, 100, 56, 200, 112, 144, 225, 32,
			195, 65, 134, 131, 12, 7, 25, 14, 50, 28,
			100, 56, 200, 112, 144, 225, 32, 195, 65, 134,
			131, 12, 7, 25, 14, 50, 28, 100, 56, 200,
			112, 144, 225, 32, 195, 65, 134, 131, 12, 7,
			25, 14, 50, 28, 100, 56, 200, 112, 144, 225,
			32, 195, 65, 134, 131, 12, 7, 25, 14, 50,
			28, 100, 56, 200, 112, 144, 225, 32, 195, 65,
			134, 131, 12, 7, 25, 14, 50, 28, 100, 56,
			200, 112, 144, 225, 32, 195, 65, 134, 131, 12,
			7, 25, 14, 50, 28, 100, 56, 200, 112, 144,
			225, 32, 195, 65, 134, 131, 12, 7, 25, 14,
			50, 28, 100, 56, 200, 112, 144, 225, 32, 195,
			65, 134, 131, 12, 7, 25, 14, 50, 28, 100,
			56, 200, 112, 144, 225, 32, 195, 65, 134, 131,
			12, 7, 25, 14, 50, 28, 100, 56, 200, 112,
			144, 225, 32, 195, 65, 134, 131, 12, 7, 25,
			14, 50, 28, 100, 56, 200, 112, 144, 225, 32,
			195, 65, 134, 131, 12, 7, 25, 14, 50, 28,
			100, 56, 200, 112, 144, 225, 32, 195, 65, 134,
			131, 12, 7, 25, 14, 50, 28, 100, 56, 200,
			112, 144, 225, 32, 195, 65, 134, 131, 12, 7,
			25, 14, 50, 28, 100, 56, 200, 112, 144, 225,
			32, 195, 65, 134, 131, 12, 7, 25, 14, 50,
			28, 100, 56, 200, 112, 144, 225, 32, 195, 65,
			134, 131, 146, 124, 59, 246, 17, 166, 40, 223,
			38, 197, 110, 236, 67, 76, 81, 177, 75, 210,
			253, 216, 135, 152, 162, 116, 63, 59, 70, 254,
			43, 93, 143, 125, 144, 105, 201, 183, 233, 83,
			18, 225, 178, 14, 85, 236, 34, 146, 8, 151,
			117, 168, 116, 31, 49, 59, 70, 184, 172, 131,
			228, 219, 244, 233, 243, 125, 220, 195, 251, 216,
			135, 153, 146, 178, 214, 236, 24, 17, 17, 135,
			205, 252, 121, 236, 3, 77, 195, 225, 109, 254,
			18, 113, 10, 231, 186, 246, 83, 174, 105, 68,
			229, 35, 151, 235, 218, 199, 185, 210, 105, 226,
			92, 215, 235, 190, 214, 52, 162, 22, 206, 117,
			237, 118, 94, 211, 136, 111, 87, 71, 92, 215,
			46, 245, 58, 181, 137, 115, 93, 47, 171, 174,
			105, 68, 227, 122, 220, 252, 229, 240, 54, 246,
			17, 255, 71, 223, 179, 181, 92, 200, 52, 93,
			83, 51, 91, 235, 21, 96, 211, 213, 181, 101,
			107, 252, 143, 251, 82, 100, 31, 143, 190, 194,
			70, 228, 219, 135, 247, 197, 107, 219, 111, 46,
			132, 139, 240, 133, 226, 210, 172, 149, 58, 194,
			221, 247, 220, 93, 158, 181, 82, 103, 184, 136,
			123, 157, 187, 174, 89, 43, 93, 13, 119, 127,
			115, 119, 109, 214, 74, 61, 194, 69, 68, 20,
			89, 190, 92, 172, 110, 61, 95, 190, 45, 118,
			233, 254, 122, 180, 136, 222, 225, 74, 183, 155,
			111, 72, 178, 210, 31, 114, 146, 222, 169, 162,
			35, 110, 75, 0, 0, 0, 37, 116, 69, 88,
			116, 100, 97, 116, 101, 58, 99, 114, 101, 97,
			116, 101, 0, 50, 48, 50, 52, 45, 48, 53,
			45, 50, 50, 84, 50, 51, 58, 52, 54, 58,
			53, 48, 43, 48, 48, 58, 48, 48, 148, 168,
			104, 46, 0, 0, 0, 37, 116, 69, 88, 116,
			100, 97, 116, 101, 58, 109, 111, 100, 105, 102,
			121, 0, 50, 48, 50, 52, 45, 48, 53, 45,
			50, 50, 84, 50, 51, 58, 52, 54, 58, 50,
			53, 43, 48, 48, 58, 48, 48, 189, 8, 246,
			44, 0, 0, 0, 40, 116, 69, 88, 116, 100,
			97, 116, 101, 58, 116, 105, 109, 101, 115, 116,
			97, 109, 112, 0, 50, 48, 50, 52, 45, 48,
			53, 45, 50, 50, 84, 50, 51, 58, 53, 55,
			58, 52, 49, 43, 48, 48, 58, 48, 48, 246,
			113, 78, 153, 0, 0, 0, 25, 116, 69, 88,
			116, 83, 111, 102, 116, 119, 97, 114, 101, 0,
			112, 97, 105, 110, 116, 46, 110, 101, 116, 32,
			52, 46, 48, 46, 49, 48, 173, 10, 10, 192,
			0, 0, 0, 0, 73, 69, 78, 68, 174, 66,
			96, 130
		};
	}
}
namespace MiWatchCompiler.OldHelpers
{
	public static class BinaryExtender
	{
		public static string ExtendTo(this int val, int cnt)
		{
			string text = val.ToString();
			for (int i = text.Length; i < cnt; i++)
			{
				text = " " + text;
			}
			return text;
		}

		public static bool IsArabic(this string val)
		{
			if (string.IsNullOrEmpty(val))
			{
				return false;
			}
			for (int i = 0; i < val.Length; i++)
			{
				if ((val[i] & 0xFF00) == 65024)
				{
					return true;
				}
			}
			return false;
		}

		public static int GetDWordAligned(this int v)
		{
			int num = v % 4;
			int num2 = v / 4 * 4;
			if (num <= 0)
			{
				return num2;
			}
			return num2 + 4;
		}

		public static uint GetDWordAligned(this uint v)
		{
			uint num = v % 4u;
			uint num2 = v / 4u * 4;
			if (num == 0)
			{
				return num2;
			}
			return num2 + 4;
		}

		public static byte[] ReverseDWord(this byte[] data, int cprType)
		{
			if (cprType != 1)
			{
				return data;
			}
			for (int i = 0; i < data.Length - 4; i += 4)
			{
				byte b = data[i];
				byte b2 = data[i + 1];
				byte b3 = data[i + 2];
				byte b4 = data[i + 3];
				data[i] = b3;
				data[i + 1] = b2;
				data[i + 2] = b;
				data[i + 3] = b4;
			}
			return data;
		}

		public static byte[] To32Argb(this byte[] data, int cprType)
		{
			byte[] array = data;
			switch (cprType)
			{
			case 0:
			{
				int num3 = data.Length / 3 * 4;
				array = new byte[num3];
				int num4 = 0;
				for (int j = 0; j < num3 - 4; j += 4)
				{
					byte b = data[num4];
					byte b2 = data[num4 + 1];
					byte b3 = data[num4 + 2];
					byte b4 = byte.MaxValue;
					array[j] = b3;
					array[j + 1] = b2;
					array[j + 2] = b;
					array[j + 3] = b4;
					num4 += 3;
				}
				break;
			}
			case 3:
			{
				int num = data.Length * 4;
				array = new byte[num];
				int num2 = 0;
				for (int i = 0; i < num - 4; i += 4)
				{
					array[i] = data[num2];
					array[i + 1] = data[num2];
					array[i + 2] = data[num2];
					array[i + 3] = byte.MaxValue;
					num2++;
				}
				break;
			}
			}
			return array;
		}

		public static byte[] AlignByWord(this byte[] data)
		{
			if (data == null)
			{
				return null;
			}
			int num = data.Length % 2;
			if (num > 0)
			{
				num = data.Length + 1;
				byte[] array = new byte[num];
				Array.Copy(data, array, num - 1);
				data = array;
			}
			return data;
		}

		public static byte[] AlignByDWord(this byte[] data)
		{
			if (data == null)
			{
				return null;
			}
			if (data.Length % 4 > 0)
			{
				byte[] array = new byte[data.Length / 4 * 4 + 4];
				Array.Copy(data, array, data.Length);
				data = array;
			}
			return data;
		}

		public static byte[] AppendZero(this byte[] data)
		{
			if (data == null)
			{
				return null;
			}
			Array.Resize(ref data, data.Length + 1);
			return data;
		}

		public static byte[] AppendZero(this byte[] data, int len)
		{
			if (data == null)
			{
				return null;
			}
			Array.Resize(ref data, data.Length + len);
			return data;
		}

		public static byte[] AppendZero(this byte[] data, uint len)
		{
			return data.AppendZero((int)len);
		}

		public static uint GetDWord(this byte[] data, uint offset = 0u, uint bigEndian = 0u)
		{
			byte[] array = new byte[4];
			Array.Copy(data, offset, array, 0L, array.Length);
			if (bigEndian == 1)
			{
				array = array.Reverse().ToArray();
			}
			return BitConverter.ToUInt32(array, 0);
		}

		public static void SetDWord(this byte[] data, uint offset = 0u, uint val = 0u, uint bigEndian = 0u)
		{
			byte[] array = BitConverter.GetBytes(val);
			if (bigEndian == 1)
			{
				array = array.Reverse().ToArray();
			}
			Array.Copy(array, 0L, data, offset, array.Length);
		}

		public static void SetDWord(this byte[] data, uint offset = 0u, int val = 0, uint bigEndian = 0u)
		{
			data.SetDWord(offset, (uint)val, bigEndian);
		}

		public static string GetAsciiString(this byte[] data, uint offset = 0u)
		{
			uint num;
			for (num = 0u; data[offset + num] != 0; num++)
			{
			}
			byte[] array = new byte[num];
			Array.Copy(data, offset, array, 0L, num);
			return Encoding.ASCII.GetString(array);
		}

		public static string GetUnicodeString(this byte[] data, uint offset = 0u, uint bigEndian = 0u)
		{
			uint num;
			for (num = 0u; data.GetWord(offset + num, bigEndian) != 0; num += 2)
			{
			}
			byte[] array = new byte[num];
			Array.Copy(data, offset, array, 0L, num);
			if (bigEndian == 1)
			{
				for (int i = 0; i < num; i += 2)
				{
					byte b = array[i + 1];
					array[i + 1] = array[i];
					array[i] = b;
				}
			}
			return Encoding.Unicode.GetString(array);
		}

		public static int SetUnicodeString(this byte[] data, uint offset = 0u, string str = "", uint bigEndian = 0u)
		{
			if (string.IsNullOrEmpty(str))
			{
				return 0;
			}
			byte[] array = Encoding.Unicode.GetBytes(str).AppendZero().AlignByDWord();
			int num = array.Length;
			if (bigEndian == 1)
			{
				for (int i = 0; i < num; i += 2)
				{
					byte b = array[i + 1];
					array[i + 1] = array[i];
					array[i] = b;
				}
			}
			Array.Copy(array, 0L, data, offset, num);
			return num;
		}

		public static int SetUnicodeStringNoAlign(this byte[] data, uint offset = 0u, string str = "", uint bigEndian = 0u)
		{
			if (string.IsNullOrEmpty(str))
			{
				return 0;
			}
			byte[] bytes = Encoding.Unicode.GetBytes(str);
			int num = bytes.Length;
			if (bigEndian == 1)
			{
				for (int i = 0; i < num; i += 2)
				{
					byte b = bytes[i + 1];
					bytes[i + 1] = bytes[i];
					bytes[i] = b;
				}
			}
			Array.Copy(bytes, 0L, data, offset, num);
			return num;
		}

		public static string GetUTF8String(this byte[] data, uint offset = 0u, int strlen = 0, uint bigEndian = 0u)
		{
			int i = 0;
			if (strlen > 0)
			{
				i = strlen;
			}
			else
			{
				for (; data[offset + i] != 0; i++)
				{
				}
			}
			byte[] array = new byte[i];
			Array.Copy(data, offset, array, 0L, i);
			if (bigEndian == 1)
			{
				for (int j = 0; j < i; j += 2)
				{
					byte b = array[j + 1];
					array[j + 1] = array[j];
					array[j] = b;
				}
			}
			return Encoding.UTF8.GetString(array);
		}

		public static byte[] GetUnicodeArray(this byte[] data, uint offset = 0u, uint bigEndian = 0u)
		{
			uint num;
			for (num = 0u; data.GetWord(offset + num, bigEndian) != 0; num += 2)
			{
			}
			byte[] array = new byte[num];
			Array.Copy(data, offset, array, 0L, num);
			if (bigEndian == 1)
			{
				for (int i = 0; i < num; i += 2)
				{
					byte b = array[i + 1];
					array[i + 1] = array[i];
					array[i] = b;
				}
			}
			return array;
		}

		public static string GetUnicodeMultiString(this byte[] data, uint[] offsetList)
		{
			return string.Join("|", offsetList.Select((uint o) => data.GetUnicodeString(o)));
		}

		public static ushort GetWord(this byte[] data, uint offset = 0u, uint bigEndian = 0u)
		{
			byte[] array = new byte[2];
			Array.Copy(data, offset, array, 0L, array.Length);
			if (bigEndian == 1)
			{
				array = array.Reverse().ToArray();
			}
			return (ushort)((array[1] << 8) | array[0]);
		}

		public static void SetWord(this byte[] data, uint offset = 0u, ushort val = 0, uint bigEndian = 0u)
		{
			byte[] array = BitConverter.GetBytes(val);
			if (bigEndian == 1)
			{
				array = array.Reverse().ToArray();
			}
			Array.Copy(array, 0L, data, offset, array.Length);
		}

		public static void SetWord(this byte[] data, uint offset = 0u, uint val = 0u, uint bigEndian = 0u)
		{
			data.SetWord(offset, (ushort)val, bigEndian);
		}

		public static void SetWord(this byte[] data, uint offset = 0u, int val = 0, uint bigEndian = 0u)
		{
			data.SetWord(offset, (ushort)val, bigEndian);
		}

		public static byte GetByte(this byte[] data, uint offset = 0u)
		{
			return data[offset];
		}

		public static byte[] GetByteArray(this byte[] data, uint offset = 0u, uint len = 1u)
		{
			byte[] array = new byte[len];
			Array.Copy(data, offset, array, 0L, array.Length);
			return array;
		}

		public static void SetByteArray(this byte[] data, int offset, byte[] src)
		{
			Array.Copy(src, 0, data, offset, src.Length);
		}

		public static void SetByteArray(this byte[] data, uint offset, byte[] src)
		{
			Array.Copy(src, 0L, data, offset, src.Length);
		}

		public static uint GetLeftAlignedDWord(this byte[] data)
		{
			int length = data.Length;
			byte[] array = new byte[4];
			Array.Copy(data, array, length);
			return (uint)((array[0] << 24) | (array[1] << 16) | (array[2] << 8) | array[3]);
		}

		public static byte[] GetBytes(this uint data, int length = 4)
		{
			byte[] sourceArray = BitConverter.GetBytes(data).Reverse().ToArray();
			byte[] array = new byte[length];
			Array.Copy(sourceArray, array, length);
			return array;
		}

		public static byte[] HexToByteArray(this string hexString, bool rev = true)
		{
			if (hexString.Length % 2 != 0)
			{
				throw new ArgumentException(string.Format(CultureInfo.InvariantCulture, "The binary key cannot have an odd number of digits: {0}", hexString));
			}
			byte[] array = new byte[hexString.Length / 2];
			for (int i = 0; i < array.Length; i++)
			{
				string s = hexString.Substring(i * 2, 2);
				array[i] = byte.Parse(s, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
			}
			if (rev)
			{
				return array.Reverse().ToArray();
			}
			return array;
		}

		public static uint CountBits(this uint value)
		{
			uint num = value;
			num -= (num >> 1) & 0x55555555;
			num = (num & 0x33333333) + ((num >> 2) & 0x33333333);
			return ((num + (num >> 4)) & 0xF0F0F0F) * 16843009 >> 24;
		}

		public static uint CountLeadingZeroes(this uint x)
		{
			x |= x >> 1;
			x |= x >> 2;
			x |= x >> 4;
			x |= x >> 8;
			x |= x >> 16;
			x -= (x >> 1) & 0x55555555;
			x = ((x >> 2) & 0x33333333) + (x & 0x33333333);
			x = ((x >> 4) + x) & 0xF0F0F0Fu;
			x += x >> 8;
			x += x >> 16;
			return 32 - (x & 0x3F);
		}

		public static IEnumerable<string> SplitInParts(this string s, int partLength)
		{
			if (s == null) yield break;
			if (partLength <= 0) partLength = 1;
			for (int i = 0; i < s.Length; i += partLength)
				yield return s.Substring(i, Math.Min(partLength, s.Length - i));
		}

		public static string ToHex(this byte[] bytes)
		{
			char[] array = new char[bytes.Length * 2];
			int num = 0;
			int num2 = 0;
			while (num < bytes.Length)
			{
				byte b = (byte)(bytes[num] >> 4);
				array[num2] = (char)((b > 9) ? (b + 55 + 32) : (b + 48));
				b = (byte)(bytes[num] & 0xFu);
				array[++num2] = (char)((b > 9) ? (b + 55 + 32) : (b + 48));
				num++;
				num2++;
			}
			return new string(array);
		}

		public static byte[] HexToBytes(this string str)
		{
			if (str.Length == 0 || str.Length % 2 != 0)
			{
				return new byte[0];
			}
			byte[] array = new byte[str.Length / 2];
			int num = 0;
			int num2 = 0;
			while (num < array.Length)
			{
				char c = str[num2];
				array[num] = (byte)(((c > '9') ? ((c > 'Z') ? (c - 97 + 10) : (c - 65 + 10)) : (c - 48)) << 4);
				c = str[++num2];
				array[num] |= (byte)((c > '9') ? ((c > 'Z') ? (c - 97 + 10) : (c - 65 + 10)) : (c - 48));
				num++;
				num2++;
			}
			return array;
		}
	}
}
