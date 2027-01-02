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
using System.Xml;
using System.Xml.Serialization;
using XiaomiWatch.Common.App;
using XiaomiWatch.Common.Compress.Deflate;
using XiaomiWatch.Common.Decompress;
using XiaomiWatch.Common.FaceFile;

namespace XiaomiWatch.Common
{
	public class AnimationHelper
	{
		private enum AnimationTypeEnum
		{
			Loop,
			FadeIn,
			FadeOut
		}

		public static Tuple<int, int> GetAnimationData(FaceWidget widget)
		{
			if (widget == null)
			{
				throw new ApplicationException("Failed to pack animation");
			}
			if (string.IsNullOrWhiteSpace(widget.Name))
			{
				throw new ApplicationException("Animation is missing a name");
			}
			if (!Enumerable.Contains(widget.Name, '[') || !Enumerable.Contains(widget.Name, ']'))
			{
				throw new ApplicationException("Failed to pack button action: missing or wrong app name");
			}
			string[] array = widget.Name.Split('[', ']')[1].Split(new char[1] { '@' });
			if (array == null || array.Length != 2)
			{
				throw new ApplicationException("Failed to pack animation: wrong animation params");
			}
			Tuple<int, int> tuple = null;
			try
			{
				int item = int.Parse(array[0]);
				return new Tuple<int, int>(int.Parse(array[1]), item);
			}
			catch
			{
				throw new ApplicationException("Animation count/delay is not integer value: " + array[0] + "/" + array[1]);
			}
		}
	}
	public static class BinaryExtender
	{
		public static string TrimSingleTrailingQuote(this string str)
		{
			str = str.TrimEnd(Array.Empty<char>());
			if (str.EndsWith("\"") && str.Length > 0)
			{
				return str.Substring(0, str.Length - 1);
			}
			return str;
		}

		public static string GetLastDirectory(this string path)
		{
			if (string.IsNullOrWhiteSpace(path))
			{
				return path;
			}
			path = path.Trim(new char[1] { '\\' });
			int num = path.LastIndexOf('\\');
			if (num < 0)
			{
				return path;
			}
			return path.Substring(num + 1);
		}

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

		public static byte[] ReverseWord(this byte[] data)
		{
			for (int i = 0; i < data.Length - 2; i += 2)
			{
				byte b = data[i];
				byte b2 = (data[i] = data[i + 1]);
				data[i + 1] = b;
			}
			return data;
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
			case 1:
			{
				int num5 = data.Length / 3 * 4;
				array = new byte[num5];
				int num6 = 0;
				for (int k = 0; k < num5 - 4; k += 4)
				{
					byte b = data[num6];
					byte b2 = data[num6 + 1];
					byte b3 = data[num6 + 2];
					byte b4 = byte.MaxValue;
					array[k] = b;
					array[k + 1] = b2;
					array[k + 2] = b3;
					array[k + 3] = b4;
					num6 += 3;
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

		public static byte[] Rgb565AlphaToRGBA(this byte[] data)
		{
			byte[] array = data;
			int num = data.Length / 3 * 4;
			array = new byte[num];
			int num2 = 0;
			for (int i = 0; i < num - 4; i += 4)
			{
				byte b = (byte)(data[num2 + 1] >> 3);
				byte num3 = (byte)(((data[num2 + 1] & 7) << 3) | (data[num2] >> 5));
				byte b2 = (byte)(data[num2] & 0x1Fu);
				byte b3 = data[num2 + 2];
				byte b4 = (byte)(b * 527 + 23 >> 6);
				byte b5 = (byte)(num3 * 259 + 33 >> 6);
				byte b6 = (array[i] = (byte)(b2 * 527 + 23 >> 6));
				array[i + 1] = b5;
				array[i + 2] = b4;
				array[i + 3] = b3;
				num2 += 3;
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

		public static uint GetDWord(this byte[] data, int offset = 0, uint bigEndian = 0u)
		{
			return data.GetDWord((uint)offset, bigEndian);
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

		public static void SetDWord(this byte[] data, int offset = 0, uint val = 0u, uint bigEndian = 0u)
		{
			data.SetDWord((uint)offset, val, bigEndian);
		}

		public static void SetDWord(this byte[] data, int offset = 0, int val = 0, uint bigEndian = 0u)
		{
			data.SetDWord((uint)offset, (uint)val, bigEndian);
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

		public static string GetUtf8String(this byte[] data, uint offset = 0u)
		{
			uint num;
			for (num = 0u; data[offset + num] != 0; num++)
			{
			}
			byte[] array = new byte[num];
			Array.Copy(data, offset, array, 0L, num);
			return Encoding.UTF8.GetString(array);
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

		public static string[] GetUTF8StringArray(this byte[] data, uint offset = 0u, uint strlen = 0u, uint bigEndian = 0u)
		{
			List<string> list = new List<string>();
			for (uint num = 0u; num < strlen; num++)
			{
				for (; data[offset + num] != 0; num++)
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
				list.Add(Encoding.UTF8.GetString(array));
			}
			return list.ToArray();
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

		public static ushort GetWord(this byte[] data, int offset = 0, int bigEndian = 0)
		{
			return data.GetWord((uint)offset, (uint)bigEndian);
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

		public static void SetWord(this byte[] data, int offset = 0, ushort val = 0, uint bigEndian = 0u)
		{
			data.SetWord((uint)offset, val, bigEndian);
		}

		public static void SetWord(this byte[] data, int offset = 0, int val = 0, uint bigEndian = 0u)
		{
			data.SetWord((uint)offset, (ushort)val, bigEndian);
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

		public static byte GetByte(this byte[] data, int offset = 0)
		{
			return data[offset];
		}

		public static byte GetByte(this byte[] data, uint offset = 0u)
		{
			return data[offset];
		}

		public static byte[] ShiftLeft(this byte[] data, int bits)
		{
			int num = 0;
			for (int i = 0; i < data.Length; i++)
			{
				byte b = data[i];
				data[i] = (byte)((b << bits) | num);
				num = b >> 8 - bits;
			}
			if (num > 0)
			{
				data = data.AppendZero();
				data[^1] = (byte)num;
			}
			return data;
		}

		public static byte[] GetByteArray(this byte[] src, int offset = 0, int len = 1)
		{
			return src.GetByteArray((uint)offset, (uint)len);
		}

		public static byte[] GetByteArray(this byte[] src, uint offset = 0u, int len = 1)
		{
			return src.GetByteArray(offset, (uint)len);
		}

		public static byte[] GetByteArray(this byte[] src, uint offset = 0u, uint len = 1u)
		{
			uint num = len;
			if (offset + num > src.Length)
			{
				num = (uint)src.Length - offset;
			}
			byte[] array = new byte[len];
			Array.Copy(src, offset, array, 0L, num);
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

		public static byte[] ConvertToRGBA(this byte[] src)
		{
			if (src == null)
			{
				return src;
			}
			byte[] src2 = src.Take(1024).ToArray();
			byte[] array = src.Skip(1024).ToArray();
			byte[] array2 = new byte[array.Length * 4];
			int num = 0;
			foreach (byte b in array)
			{
				array2.SetByteArray(num, src2.GetByteArray(b * 4, 4));
				num += 4;
			}
			return array2;
		}

		public static byte[] ConvertToIndexed8(this uint[] src, uint[] colors)
		{
			if (src == null || colors == null)
			{
				return null;
			}
			List<uint> colorTable = new List<uint>(colors);
			return src.Select((uint x) => (byte)colorTable.IndexOf(x)).ToArray();
		}

		public static IEnumerable<byte[]> Split(this byte[] src, int size)
		{
			if (src == null) yield break;
			if (size <= 0) size = 1;
			for (int i = 0; i < src.Length; i += size)
			{
				int n = Math.Min(size, src.Length - i);
				byte[] part = new byte[n];
				Array.Copy(src, i, part, 0, n);
				yield return part;
			}
		}
	}
	public class PathHelper
	{
		private static string pathApp;

		private static string pathImages;

		private static string pathImagesAod;

		public static string PathApp => pathApp;

		public static string PathImages => pathImages;

		public static string PathImagesAod => pathImagesAod;

		public static void SetRootPath(string root)
		{
			pathApp = root + "/app";
			pathImages = root + "/images";
			pathImagesAod = root + "/AOD/images";
		}
	}
	public class WatchDetector
	{
		private static ushort height;

		private static uint offsetPreviewImg;

		private static ushort width;

		private const uint OffsetPreviewV2 = 32u;

		private const uint OffsetPreviewV3 = 89u;

		private const uint OffsetFaceId = 40u;

		private static List<(WatchType type, int width, int height)> previewSize = new List<(WatchType, int, int)>
		{
			(WatchType.Gen2, 246, 246),
			(WatchType.Gen3, 280, 280),
			(WatchType.MiWatchS3, 326, 326),
			(WatchType.MiWatchS3, 464, 464),
			(WatchType.MiWatchS4, 326, 326),
			(WatchType.MiWatchS4, 464, 464),
			(WatchType.RedmiWatch2, 178, 178),
			(WatchType.RedmiWatch2Lite, 178, 178),
			(WatchType.RedmiWatch3, 234, 270),
			(WatchType.RedmiWatch3Active, 156, 182),
			(WatchType.RedmiWatch4, 234, 270),
			(WatchType.RedmiWatch4, 390, 450),
			(WatchType.RedmiWatch5, 432, 514),
			(WatchType.RedmiWatch5Active, 180, 216),
			(WatchType.RedmiWatch5Active, 320, 385),
			(WatchType.RedmiWatch5Lite, 244, 298),
			(WatchType.RedmiWatch5Lite, 410, 502),
			(WatchType.RedmiBandPro, 110, 208),
			(WatchType.MiBand8, 122, 310),
			(WatchType.MiBand9, 122, 310),
			(WatchType.MiBand9, 192, 490),
			(WatchType.MiBand10, 212, 520),
			(WatchType.MiBand7Pro, 220, 358),
			(WatchType.MiBand8Pro, 230, 328),
			(WatchType.MiBand8Pro, 336, 480),
			(WatchType.MiBand9Pro, 230, 328),
			(WatchType.MiBand9Pro, 336, 480)
		};

		public static WatchType GetWatchType(byte[] data, int watchVersion)
		{
			string text = "";
			switch (watchVersion)
			{
			case 1:
				return WatchType.Gen1;
			case 2:
				offsetPreviewImg = data.GetDWord(32u);
				width = data.GetWord(offsetPreviewImg + 4);
				height = data.GetWord(offsetPreviewImg + 6);
				text = data.GetAsciiString(40u);
				break;
			case 3:
				offsetPreviewImg = data.GetDWord(89u);
				if (data.GetByte(offsetPreviewImg) != 1)
				{
					throw new ApplicationException($"Watchface has wrong preview data, version: {watchVersion}");
				}
				width = data.GetWord(offsetPreviewImg + 5);
				height = data.GetWord(offsetPreviewImg + 7);
				break;
			}
			WatchType watchType = GetWatchType(width, height);
			if (watchType == WatchType.RedmiWatch3 && text.StartsWith("365"))
			{
				watchType = WatchType.RedmiWatch4;
			}
			if (watchType == WatchType.MiBand8 && text.StartsWith("366"))
			{
				watchType = WatchType.MiBand9;
			}
			if (watchType == WatchType.MiBand8 && text.StartsWith("1209"))
			{
				watchType = WatchType.MiBand9;
			}
			if (watchType == WatchType.MiBand8Pro && text.StartsWith("1209"))
			{
				watchType = WatchType.MiBand9Pro;
			}
			return watchType;
		}

		public static WatchType GetWatchType(int width, int height)
		{
			(WatchType, int, int)? tuple = previewSize.Where(((WatchType type, int width, int height) c) => c.width == width && c.height == height).Cast<(WatchType, int, int)?>().FirstOrDefault();
			if (tuple.HasValue)
			{
				return tuple.Value.Item1;
			}
			return WatchType.Undefined;
		}

		public static (int width, int height) GetWatchPreviewSize(WatchType watchType)
		{
			(WatchType, int, int)? tuple = previewSize.Where(((WatchType type, int width, int height) c) => c.type == watchType).Cast<(WatchType, int, int)?>().FirstOrDefault();
			if (tuple.HasValue)
			{
				return (tuple.Value.Item2, tuple.Value.Item3);
			}
			return (0, 0);
		}
	}
	public class WatchScreen
	{
		public static int GetScreenHeight(int watchTypeId)
		{
			return GetScreenHeight((WatchType)watchTypeId);
		}

		public static int GetScreenHeight(WatchType watchType)
		{
			return watchType switch
			{
				WatchType.Gen1 => 454, 
				WatchType.Gen2 => 466, 
				WatchType.Gen3 => 480, 
				WatchType.MiWatchS3 => 466, 
				WatchType.MiWatchS4 => 466, 
				WatchType.RedmiWatch2 => 360, 
				WatchType.RedmiWatch2Lite => 360, 
				WatchType.RedmiWatch3 => 450, 
				WatchType.RedmiWatch4 => 450, 
				WatchType.RedmiWatch5 => 514, 
				WatchType.RedmiBandPro => 456, 
				WatchType.MiBand7Pro => 456, 
				WatchType.MiBand8 => 490, 
				WatchType.MiBand9 => 490, 
				WatchType.MiBand10 => 520, 
				WatchType.MiBand8Pro => 480, 
				WatchType.MiBand9Pro => 480, 
				WatchType.RedmiWatch3Active => 280, 
				WatchType.RedmiWatch5Active => 385, 
				WatchType.RedmiWatch5Lite => 502, 
				_ => 0, 
			};
		}

		public static int GetScreenWidth(int watchTypeId)
		{
			return GetScreenWidth((WatchType)watchTypeId);
		}

		public static int GetScreenWidth(WatchType watchType)
		{
			return watchType switch
			{
				WatchType.Gen1 => 454, 
				WatchType.Gen2 => 466, 
				WatchType.Gen3 => 480, 
				WatchType.MiWatchS3 => 466, 
				WatchType.MiWatchS4 => 466, 
				WatchType.RedmiWatch2 => 320, 
				WatchType.RedmiWatch2Lite => 320, 
				WatchType.RedmiWatch3 => 390, 
				WatchType.RedmiWatch4 => 390, 
				WatchType.RedmiWatch5 => 432, 
				WatchType.RedmiWatch3Active => 240, 
				WatchType.MiBand7Pro => 280, 
				WatchType.MiBand8 => 192, 
				WatchType.MiBand9 => 192, 
				WatchType.MiBand10 => 212, 
				WatchType.MiBand8Pro => 336, 
				WatchType.MiBand9Pro => 336, 
				WatchType.RedmiBandPro => 368, 
				WatchType.RedmiWatch5Active => 320, 
				WatchType.RedmiWatch5Lite => 410, 
				_ => 0, 
			};
		}
	}
	public enum WatchType
	{
		Undefined = 0,
		Gen1 = 1,
		Gen2 = 3,
		Gen3 = 4,
		RedmiWatch2 = 5,
		MiBand7Pro = 6,
		RedmiWatch3 = 7,
		RedmiBandPro = 8,
		MiBand8 = 9,
		RedmiWatch2Lite = 10,
		MiBand8Pro = 11,
		RedmiWatch3Active = 12,
		MiWatchS3 = 362,
		RedmiWatch4 = 365,
		MiBand9 = 366,
		RedmiWatch5Active = 3651,
		RedmiWatch5Lite = 3652,
		MiBand9Pro = 367,
		RedmiWatch5 = 465,
		MiWatchS4 = 462,
		MiBand10 = 466
	}
}
namespace XiaomiWatch.Common.FaceFile
{
	public class FaceAction
	{
		public uint ActionId { get; set; }

		public uint AppId { get; set; }

		[XmlIgnore]
		public uint Id { get; set; }

		public string ImageName { get; set; }

		public byte[] RawData { get; set; }
	}
	public class FaceAppItem
	{
		public uint Id { get; set; }

		public string Name { get; set; }
	}
	public class FaceItemDataSrc
	{
		public const string Hour = "0811";

		public const string HourLow = "0911";

		public const string HourHigh = "1000911";

		public const string Minute = "1011";

		public const string MinuteLow = "1111";

		public const string MinuteHigh = "1211";

		public const string Second = "1811";

		public const string SecondLow = "1911";

		public const string SecondHigh = "1001911";

		public const string AMPM = "0813";

		public const string Month = "1012";

		public const string Day = "1812";

		public const string DayLow = "1912";

		public const string DayHigh = "1001912";

		public const string Weekday = "2012";

		public const string Param182A = "12818";

		public const string Param182B_Vitality = "22818";

		public const string Steps = "0821";

		public const string StepsPercent = "1021";

		public const string Hrm = "0822";

		public const string HrmInverval = "1022";

		public const string Calories = "0823";

		public const string CaloriesPercent = "1023";

		public const string DistanceMeters = "0851";

		public const string DistanceMetersD1 = "0951";

		public const string DistanceMetersD2 = "10951";

		public const string DistanceMetersD3 = "20951";

		public const string DistanceKm = "1051";

		public const string ActivityCount = "0824";

		public const string Stress = "0826";

		public const string Sleep = "0828";

		public const string Battery = "0841";

		public const string BatteryCharging = "1041";

		public const string SleepStatus = "1841";

		public const string BluetoothStatus = "2041";

		public const string ScreenLockStatus = "3041";

		public const string WeatherTemp = "2031";

		public const string WeatherTempFahr = "40009031";

		public const string WeatherType = "3031";

		public const string WeatherAir = "5031";

		public static ushort Parse(string dataSrcValue)
		{
			if (dataSrcValue.Length > 4)
			{
				string text = dataSrcValue.Substring(dataSrcValue.Length - 4);
				string s = dataSrcValue.Replace(text, "");
				ushort num = ushort.Parse(text, NumberStyles.HexNumber);
				ushort num2 = ushort.Parse(s, NumberStyles.HexNumber);
				return (ushort)(num + num2);
			}
			return ushort.Parse(dataSrcValue, NumberStyles.HexNumber);
		}
	}
	public class FaceProject
	{
		[XmlAttribute]
		public int DeviceType { get; set; }

		public FaceScreen Screen { get; set; }

		[XmlIgnore]
		public bool IsAOD { get; set; }

		public FaceProject()
		{
			Screen = new FaceScreen();
		}

		public string Serialize()
		{
			XmlSerializerNamespaces xmlSerializerNamespaces = new XmlSerializerNamespaces();
			xmlSerializerNamespaces.Add(string.Empty, string.Empty);
			XmlSerializer xmlSerializer = new XmlSerializer(typeof(FaceProject));
			StringWriter stringWriter = new StringWriter();
			using XmlWriter xmlWriter = XmlWriter.Create(stringWriter);
			xmlSerializer.Serialize(xmlWriter, this, xmlSerializerNamespaces);
			return stringWriter.ToString();
		}

		public static FaceProject Deserialize(string str)
		{
			new XmlSerializerNamespaces().Add(string.Empty, string.Empty);
			XmlSerializer xmlSerializer = new XmlSerializer(typeof(FaceProject));
			using XmlReader xmlReader = XmlReader.Create(new StringReader(str));
			return (FaceProject)xmlSerializer.Deserialize(xmlReader);
		}
	}
	[XmlType("Screen")]
	public class FaceScreen
	{
		[XmlAttribute]
		public string Title { get; set; }

		[XmlAttribute]
		public string Bitmap { get; set; }

		[XmlElement("Widget")]
		public List<FaceWidget> Widgets { get; set; }

		public FaceScreen()
		{
			Widgets = new List<FaceWidget>();
		}
	}
	[XmlInclude(typeof(FaceWidgetImage))]
	[XmlInclude(typeof(FaceWidgetDigitalNum))]
	[XmlInclude(typeof(FaceWidgetImageList))]
	[XmlInclude(typeof(FaceWidgetCircleProgress))]
	[XmlInclude(typeof(FaceWidgetCircleProgressPlus))]
	[XmlInclude(typeof(FaceWidgetAnalogClock))]
	[XmlInclude(typeof(FaceWidgetCircularGauge))]
	[XmlInclude(typeof(FaceWidgetContainer))]
	[XmlInclude(typeof(FaceWidgetConcatenate))]
	[XmlInclude(typeof(FaceWidgetImageCacheList))]
	[XmlInclude(typeof(FaceWidgetTextPlus))]
	public class FaceWidget
	{
		[XmlAttribute]
		public int Shape { get; set; }

		[XmlAttribute]
		public string Name { get; set; }

		[XmlAttribute]
		public int X { get; set; }

		[XmlAttribute]
		public int Y { get; set; }

		[XmlAttribute]
		public int Width { get; set; }

		[XmlAttribute]
		public int Height { get; set; }

		[XmlAttribute]
		public int Alpha { get; set; }

		[XmlAttribute("Visible_Src")]
		public int DataSrcDisplay { get; set; }

		[XmlIgnore]
		public uint TargetId { get; set; }

		[XmlIgnore]
		public uint ActionId { get; set; }

		[XmlIgnore]
		public uint AnimationId { get; set; }

		[XmlIgnore]
		public uint ImageId { get; set; }

		[XmlIgnore]
		public uint Id { get; set; }

		[XmlIgnore]
		public byte Digits { get; set; }

		[XmlIgnore]
		public byte Align { get; set; }

		[XmlIgnore]
		public int TypeId { get; set; }

		[XmlIgnore]
		public virtual uint WidgetSize { get; set; } = 16u;


		public bool IsRGBA => Name.ToLower().EndsWith("_rgba");

		public bool IsAnimation => Name.ToLower().StartsWith("anim_");

		public bool IsButton => Name.ToLower().StartsWith("btn_");

		public bool IsRef => Name.ToLower().Contains("_ref[");

		public bool HasSmoothSecondAnimation => Name.ToLower().Contains("_smooth");

		public string RW3AIndex
		{
			get
			{
				System.Text.RegularExpressions.Match match = Regex.Match(Name, "^([^_]*)");
				string result = "";
				if (match.Success)
				{
					result = match.Groups[1].Value;
				}
				return result;
			}
		}

		public string RefName
		{
			get
			{
				System.Text.RegularExpressions.Match match = Regex.Match(Name.ToLower(), "_ref\\[(.+)\\]");
				string result = "";
				if (match.Success)
				{
					result = match.Groups[1].Value;
				}
				return result;
			}
		}

		public bool HasColor => Name.ToLower().Contains("_color[");

		public bool HasAngle => Name.ToLower().Contains("_angle[");

		public bool IsApp => Name.ToLower().StartsWith("app_");

		public bool IsRGB => Name.ToLower().Contains("_rgb");

		public byte[] RawData { get; set; }

		public int GetSmoothValue()
		{
			System.Text.RegularExpressions.Match match = Regex.Match(Name.ToLower(), "_smooth\\[(\\d+)\\]");
			int num = 30;
			if (match.Success && int.TryParse(match.Groups[1].Value, out var result))
			{
				num = result;
			}
			if (num < 30)
			{
				num = 30;
			}
			if (num > 1000)
			{
				num = 1000;
			}
			return num;
		}

		public uint GetColor()
		{
			System.Text.RegularExpressions.Match match = Regex.Match(Name.ToLower(), "_color\\[(.+)\\]");
			string s = "";
			if (match.Success)
			{
				s = match.Groups[1].Value;
			}
			return uint.Parse(s, NumberStyles.HexNumber);
		}

		public int GetAngle()
		{
			System.Text.RegularExpressions.Match match = Regex.Match(Name.ToLower(), "_angle\\[(\\d+)\\]");
			int num = 0;
			if (match.Success && int.TryParse(match.Groups[1].Value, out var result))
			{
				num = result;
			}
			if (num <= 0)
			{
				num = 0;
			}
			if (num >= 3600)
			{
				num = 0;
			}
			return num;
		}

		public static FaceWidget Get(byte[] bin)
		{
			int dWord = (int)bin.GetDWord(0, 0u);
			int dWord2 = (int)bin.GetDWord(4);
			int word = bin.GetWord(8);
			int word2 = bin.GetWord(12);
			int word3 = bin.GetWord(16);
			int word4 = bin.GetWord(20);
			int @byte = bin.GetByte(28);
			return new FaceWidget
			{
				Shape = dWord2,
				Name = $"unknown_{dWord}",
				X = word,
				Y = word2,
				Width = word3,
				Height = word4,
				Alpha = @byte,
				RawData = bin
			};
		}
	}
	public class FaceWidgetAnalogClock : FaceWidget
	{
		[XmlAttribute("HourHandCorrection_En")]
		public int CorrectionEnableHourHand { get; set; }

		[XmlAttribute("MinuteHandCorrection_En")]
		public int CorrectionEnableMinuteHand { get; set; }

		[XmlAttribute("Background_ImageName")]
		public string BackgroundImage { get; set; }

		[XmlAttribute("BgImage_rotate_xc")]
		public int BackImageRotateX { get; set; }

		[XmlAttribute("BgImage_rotate_yc")]
		public int BackImageRotateY { get; set; }

		[XmlAttribute("HourHand_ImageName")]
		public string HourHandImage { get; set; }

		[XmlAttribute("HourImage_rotate_xc")]
		public int HourImageRotateX { get; set; }

		[XmlAttribute("HourImage_rotate_yc")]
		public int HourImageRotateY { get; set; }

		[XmlAttribute("MinuteHand_Image")]
		public string MinuteHandImage { get; set; }

		[XmlAttribute("MinuteImage_rotate_xc")]
		public int MinuteImageRotateX { get; set; }

		[XmlAttribute("MinuteImage_rotate_yc")]
		public int MinuteImageRotateY { get; set; }

		[XmlAttribute("SecondHand_Image")]
		public string SecondHandImage { get; set; }

		[XmlAttribute("SecondImage_rotate_xc")]
		public int SecondImageRotateX { get; set; }

		[XmlAttribute("SecondImage_rotate_yc")]
		public int SecondImageRotateY { get; set; }

		[XmlIgnore]
		public uint HourTargetId { get; set; }

		[XmlIgnore]
		public uint MinuteTargetId { get; set; }

		[XmlIgnore]
		public uint SecondTargetId { get; set; }

		[XmlIgnore]
		public uint HourImageId { get; set; }

		[XmlIgnore]
		public uint MinuteImageId { get; set; }

		[XmlIgnore]
		public uint SecondImageId { get; set; }

		[XmlIgnore]
		public override uint WidgetSize { get; set; } = 32u;


		public FaceWidgetAnalogClock()
		{
			base.Shape = 27;
			base.X = 0;
			base.Y = 0;
		}

		public new static FaceWidgetAnalogClock Get(byte[] bin)
		{
			int dWord = (int)bin.GetDWord(0, 0u);
			int dWord2 = (int)bin.GetDWord(4);
			int word = bin.GetWord(8);
			int word2 = bin.GetWord(12);
			int word3 = bin.GetWord(16);
			int word4 = bin.GetWord(20);
			int word5 = bin.GetWord(24);
			int @byte = bin.GetByte(28);
			uint dWord3 = bin.GetDWord(44);
			byte[] byteArray = bin.GetByteArray(48u, dWord3);
			int dWord4 = (int)byteArray.GetDWord(0, 0u);
			int dWord5 = (int)byteArray.GetDWord(4);
			int dWord6 = (int)byteArray.GetDWord(8);
			int dWord7 = (int)byteArray.GetDWord(12);
			int dWord8 = (int)byteArray.GetDWord(16);
			int dWord9 = (int)byteArray.GetDWord(20);
			int dWord10 = (int)byteArray.GetDWord(24);
			int dWord11 = (int)byteArray.GetDWord(28);
			int dWord12 = (int)byteArray.GetDWord(32);
			int dWord13 = (int)byteArray.GetDWord(36);
			int dWord14 = (int)byteArray.GetDWord(40);
			int dWord15 = (int)byteArray.GetDWord(44);
			int byte2 = byteArray.GetByte(48);
			int byte3 = byteArray.GetByte(49);
			return new FaceWidgetAnalogClock
			{
				Shape = dWord2,
				Name = $"analogClock_{dWord}",
				X = word,
				Y = word2,
				Width = word3,
				Height = word4,
				Alpha = @byte,
				DataSrcDisplay = word5,
				CorrectionEnableHourHand = byte2,
				CorrectionEnableMinuteHand = byte3,
				BackgroundImage = ((dWord4 == -1) ? "" : $"img_{dWord4:D4}.png"),
				BackImageRotateX = dWord5,
				BackImageRotateY = dWord6,
				HourHandImage = $"img_{dWord7:D4}.png",
				HourImageRotateX = dWord8,
				HourImageRotateY = dWord9,
				MinuteHandImage = $"img_{dWord10:D4}.png",
				MinuteImageRotateX = dWord11,
				MinuteImageRotateY = dWord12,
				SecondHandImage = $"img_{dWord13:D4}.png",
				SecondImageRotateX = dWord14,
				SecondImageRotateY = dWord15
			};
		}
	}
	public class FaceWidgetCircleProgress : FaceWidget
	{
		[XmlAttribute]
		public int Radius { get; set; }

		[XmlAttribute("Rotate_xc")]
		public int RotateX { get; set; }

		[XmlAttribute("Rotate_yc")]
		public int RotateY { get; set; }

		[XmlAttribute]
		public int StartAngle { get; set; }

		[XmlAttribute]
		public int EndAngle { get; set; }

		[XmlAttribute("Line_Width")]
		public int LineWidth { get; set; }

		[XmlAttribute("Range_Min")]
		public int RangeMin { get; set; }

		[XmlAttribute("Range_Max")]
		public int RangeMax { get; set; }

		[XmlAttribute("Range_MinStep")]
		public int RangeMinStep { get; set; }

		[XmlAttribute("Range_Step")]
		public int RangeStep { get; set; }

		[XmlAttribute("Range_Max_Src")]
		public string DbSrcRangeMax { get; set; }

		[XmlAttribute("Range_Val_Src")]
		public string DbSrcRangeValue { get; set; }

		[XmlAttribute("Background_ImageName")]
		public string BackgroundImage { get; set; }

		[XmlAttribute("Foreground_ImageName")]
		public string ForegroundImage { get; set; }

		[XmlIgnore]
		public override uint WidgetSize { get; set; } = 40u;


		public FaceWidgetCircleProgress()
		{
			base.Shape = 29;
		}

		public new static FaceWidgetCircleProgress Get(byte[] bin)
		{
			int dWord = (int)bin.GetDWord(0, 0u);
			int dWord2 = (int)bin.GetDWord(4);
			int word = bin.GetWord(8);
			int word2 = bin.GetWord(12);
			int word3 = bin.GetWord(16);
			int word4 = bin.GetWord(20);
			int @byte = bin.GetByte(28);
			uint dWord3 = bin.GetDWord(44);
			byte[] byteArray = bin.GetByteArray(48u, dWord3);
			int dWord4 = (int)byteArray.GetDWord(0, 0u);
			int dWord5 = (int)byteArray.GetDWord(4);
			int dWord6 = (int)byteArray.GetDWord(8);
			int dWord7 = (int)byteArray.GetDWord(12);
			int dWord8 = (int)byteArray.GetDWord(16);
			int dWord9 = (int)byteArray.GetDWord(20);
			int word5 = byteArray.GetWord(24);
			int word6 = byteArray.GetWord(26);
			int word7 = byteArray.GetWord(28);
			int word8 = byteArray.GetWord(30);
			int dWord10 = (int)byteArray.GetDWord(32);
			int dWord11 = (int)byteArray.GetDWord(36);
			int byte2 = byteArray.GetByte(44);
			int byte3 = byteArray.GetByte(45);
			return new FaceWidgetCircleProgress
			{
				Shape = dWord2,
				Name = $"circleProgress_{dWord}",
				X = word,
				Y = word2,
				Width = word3,
				Height = word4,
				Alpha = @byte,
				Radius = dWord4,
				RotateX = dWord5,
				RotateY = dWord6,
				LineWidth = dWord7,
				StartAngle = dWord8,
				EndAngle = dWord9,
				RangeMin = word5,
				RangeMax = word6,
				RangeMinStep = word7,
				RangeStep = word8,
				DbSrcRangeMax = byte2.ToString(),
				DbSrcRangeValue = byte3.ToString(),
				BackgroundImage = ((dWord10 == -1) ? "" : $"img_{dWord10:D4}.png"),
				ForegroundImage = ((dWord11 == -1) ? "" : $"img_{dWord11:D4}.png")
			};
		}
	}
	public class FaceWidgetCircleProgressPlus : FaceWidget
	{
		[XmlAttribute]
		public int Radius { get; set; }

		[XmlAttribute("Rotate_xc")]
		public int RotateX { get; set; }

		[XmlAttribute("Rotate_yc")]
		public int RotateY { get; set; }

		[XmlAttribute]
		public int StartAngle { get; set; }

		[XmlAttribute]
		public int EndAngle { get; set; }

		[XmlAttribute("Line_Width")]
		public int LineWidth { get; set; }

		[XmlAttribute("Range_Min")]
		public int RangeMin { get; set; }

		[XmlAttribute("Range_Max")]
		public int RangeMax { get; set; }

		[XmlAttribute("Range_MinStep")]
		public int RangeMinStep { get; set; }

		[XmlAttribute("Range_Step")]
		public int RangeStep { get; set; }

		[XmlAttribute("Range_Max_Src")]
		public string DbSrcRangeMax { get; set; }

		[XmlAttribute("Range_Val_Src")]
		public string DbSrcRangeValue { get; set; }

		[XmlAttribute("Background_ImageName")]
		public string BackgroundImage { get; set; }

		[XmlAttribute("Foreground_ImageName")]
		public string ForegroundImage { get; set; }

		[XmlAttribute("Butt_cap_ending_style_En")]
		public int ButtonCapEndingStyleEnabled { get; set; }

		[XmlIgnore]
		public override uint WidgetSize { get; set; } = 40u;


		public new static FaceWidgetCircleProgressPlus Get(byte[] bin)
		{
			int dWord = (int)bin.GetDWord(0, 0u);
			int dWord2 = (int)bin.GetDWord(4);
			int word = bin.GetWord(8);
			int word2 = bin.GetWord(12);
			int word3 = bin.GetWord(16);
			int word4 = bin.GetWord(20);
			int @byte = bin.GetByte(28);
			uint dWord3 = bin.GetDWord(44);
			byte[] byteArray = bin.GetByteArray(48u, dWord3);
			int dWord4 = (int)byteArray.GetDWord(0, 0u);
			int dWord5 = (int)byteArray.GetDWord(4);
			int dWord6 = (int)byteArray.GetDWord(8);
			int dWord7 = (int)byteArray.GetDWord(12);
			int dWord8 = (int)byteArray.GetDWord(16);
			int dWord9 = (int)byteArray.GetDWord(20);
			int word5 = byteArray.GetWord(24);
			int word6 = byteArray.GetWord(26);
			int word7 = byteArray.GetWord(28);
			int word8 = byteArray.GetWord(30);
			int dWord10 = (int)byteArray.GetDWord(32);
			int dWord11 = (int)byteArray.GetDWord(36);
			int byte2 = byteArray.GetByte(44);
			int byte3 = byteArray.GetByte(45);
			return new FaceWidgetCircleProgressPlus
			{
				Shape = dWord2,
				Name = $"circleProgPlus_{dWord}",
				X = word,
				Y = word2,
				Width = word3,
				Height = word4,
				Alpha = @byte,
				Radius = dWord4,
				RotateX = dWord5,
				RotateY = dWord6,
				LineWidth = dWord7,
				StartAngle = dWord8,
				EndAngle = dWord9,
				RangeMin = word5,
				RangeMax = word6,
				RangeMinStep = word7,
				RangeStep = word8,
				DbSrcRangeMax = byte2.ToString(),
				DbSrcRangeValue = byte3.ToString(),
				BackgroundImage = ((dWord10 == -1) ? "" : $"img_{dWord10:D4}.png"),
				ForegroundImage = ((dWord11 == -1) ? "" : $"img_{dWord11:D4}.png")
			};
		}
	}
	public class FaceWidgetCircularGauge : FaceWidget
	{
		[XmlAttribute("Range_Max_Src")]
		public int DataSrcMax { get; set; }

		[XmlAttribute("Range_Val_Src")]
		public string DataSrcVal { get; set; }

		[XmlAttribute("Origo_x")]
		public int GaugeX { get; set; }

		[XmlAttribute("Origo_y")]
		public int GaugeY { get; set; }

		[XmlAttribute("StartAngle")]
		public int StartAngle { get; set; }

		[XmlAttribute("EndAngle")]
		public int EndAngle { get; set; }

		[XmlAttribute("Range_Min")]
		public int RangeMin { get; set; }

		[XmlAttribute("Range_Max")]
		public int RangeMax { get; set; }

		[XmlAttribute("Range_MinStep")]
		public int RangeMinStep { get; set; }

		[XmlAttribute("Range_Step")]
		public int RangeStep { get; set; }

		[XmlAttribute("Pointer_Bitmap")]
		public string PointerImage { get; set; }

		[XmlAttribute("Pointer_Rotate_xc")]
		public int PointerRotateX { get; set; }

		[XmlAttribute("Pointer_Rotate_yc")]
		public int PointerRotateY { get; set; }

		[XmlAttribute("Render_Height_Quality_En")]
		public int RenderHeightQualityEnabled { get; set; }

		public FaceWidgetCircularGauge()
		{
			base.Shape = 43;
		}

		public new static FaceWidgetCircularGauge Get(byte[] bin)
		{
			int dWord = (int)bin.GetDWord(0, 0u);
			int dWord2 = (int)bin.GetDWord(4);
			int word = bin.GetWord(8);
			int word2 = bin.GetWord(12);
			int word3 = bin.GetWord(16);
			int word4 = bin.GetWord(20);
			int @byte = bin.GetByte(28);
			uint dWord3 = bin.GetDWord(44);
			byte[] byteArray = bin.GetByteArray(48u, dWord3);
			int dWord4 = (int)byteArray.GetDWord(0, 0u);
			int dWord5 = (int)byteArray.GetDWord(4);
			int dWord6 = (int)byteArray.GetDWord(8);
			int dWord7 = (int)byteArray.GetDWord(12);
			int word5 = byteArray.GetWord(16);
			int word6 = byteArray.GetWord(18);
			int word7 = byteArray.GetWord(20);
			int word8 = byteArray.GetWord(22);
			int word9 = byteArray.GetWord(24);
			int word10 = byteArray.GetWord(28);
			int word11 = byteArray.GetWord(32);
			int byte2 = byteArray.GetByte(36);
			int byte3 = byteArray.GetByte(37);
			int byte4 = byteArray.GetByte(38);
			return new FaceWidgetCircularGauge
			{
				Shape = dWord2,
				Name = $"circularGauge_{dWord}",
				X = word,
				Y = word2,
				Width = word3,
				Height = word4,
				Alpha = @byte,
				GaugeX = dWord4,
				GaugeY = dWord5,
				StartAngle = dWord6,
				EndAngle = dWord7,
				RangeMin = word5,
				RangeMax = word6,
				RangeMinStep = word7,
				RangeStep = word8,
				PointerImage = ((word9 == -1) ? "" : $"img_{word9:D4}.png"),
				PointerRotateX = word10,
				PointerRotateY = word11,
				RenderHeightQualityEnabled = byte2,
				DataSrcMax = byte3,
				DataSrcVal = byte4.ToString()
			};
		}
	}
	public class FaceWidgetConcatenate : FaceWidget
	{
		[XmlAttribute]
		public int Alignment { get; set; }

		[XmlAttribute]
		public int Spacing { get; set; }

		[XmlAttribute("AutoWidth_En")]
		public int AutoWidthEnabled { get; set; }

		public new static FaceWidgetConcatenate Get(byte[] bin)
		{
			int dWord = (int)bin.GetDWord(0, 0u);
			int dWord2 = (int)bin.GetDWord(4);
			int word = bin.GetWord(8);
			int word2 = bin.GetWord(12);
			int word3 = bin.GetWord(16);
			int word4 = bin.GetWord(20);
			int @byte = bin.GetByte(28);
			uint dWord3 = bin.GetDWord(44);
			bin.GetByteArray(48u, dWord3);
			return new FaceWidgetConcatenate
			{
				Shape = dWord2,
				Name = $"concate_{dWord}",
				X = word,
				Y = word2,
				Width = word3,
				Height = word4,
				Alpha = @byte
			};
		}
	}
	public class FaceWidgetContainer : FaceWidget
	{
		public FaceWidgetContainer()
		{
			base.Shape = 34;
		}

		public new static FaceWidgetContainer Get(byte[] bin)
		{
			int dWord = (int)bin.GetDWord(0, 0u);
			int dWord2 = (int)bin.GetDWord(4);
			int word = bin.GetWord(8);
			int word2 = bin.GetWord(12);
			int word3 = bin.GetWord(16);
			int word4 = bin.GetWord(20);
			int @byte = bin.GetByte(28);
			uint dWord3 = bin.GetDWord(44);
			bin.GetByteArray(48u, dWord3);
			return new FaceWidgetContainer
			{
				Shape = dWord2,
				Name = $"container_{dWord}",
				X = word,
				Y = word2,
				Width = word3,
				Height = word4,
				Alpha = @byte
			};
		}
	}
	public class FaceWidgetDigitalNum : FaceWidget
	{
		[XmlAttribute]
		public new int Digits { get; set; }

		[XmlAttribute]
		public int Alignment { get; set; }

		[XmlAttribute]
		public int Spacing { get; set; }

		[XmlAttribute]
		public int Blanking { get; set; }

		[XmlAttribute("Value_Src")]
		public string DataSrcValue { get; set; }

		[XmlAttribute]
		public string BitmapList { get; set; }

		[XmlIgnore]
		public int BitmapListHashCode
		{
			get
			{
				if (string.IsNullOrWhiteSpace(BitmapList))
				{
					return 0;
				}
				string[] value = BitmapList.Split(new char[1] { '|' });
				return string.Join("", value).GetHashCode();
			}
		}

		[XmlIgnore]
		public override uint WidgetSize { get; set; } = 20u;


		public FaceWidgetDigitalNum()
		{
			base.Shape = 32;
		}

		public new static FaceWidgetDigitalNum Get(byte[] bin)
		{
			int dWord = (int)bin.GetDWord(0, 0u);
			int dWord2 = (int)bin.GetDWord(4);
			int word = bin.GetWord(8);
			int word2 = bin.GetWord(12);
			int word3 = bin.GetWord(16);
			int word4 = bin.GetWord(20);
			int @byte = bin.GetByte(28);
			uint dWord3 = bin.GetDWord(44);
			byte[] byteArray = bin.GetByteArray(48u, dWord3);
			int byte2 = byteArray.GetByte(0);
			int byte3 = byteArray.GetByte(1);
			int byte4 = byteArray.GetByte(2);
			int byte5 = byteArray.GetByte(3);
			int byte6 = byteArray.GetByte(4);
			dWord3 -= 5;
			byteArray = byteArray.GetByteArray(5u, dWord3);
			string text = "";
			do
			{
				uint dWord4 = byteArray.GetDWord(0, 0u);
				text += $"img_{dWord4:D4}.png";
				dWord3 -= 4;
				if (dWord3 != 0)
				{
					text += "|";
					byteArray = byteArray.GetByteArray(4u, dWord3);
				}
			}
			while (dWord3 != 0);
			return new FaceWidgetDigitalNum
			{
				Shape = dWord2,
				Name = $"digitNum_{dWord}",
				X = word,
				Y = word2,
				Width = word3,
				Height = word4,
				Alpha = @byte,
				Spacing = byte4,
				Alignment = byte5,
				Digits = byte6,
				DataSrcValue = byte2.ToString(),
				DataSrcDisplay = byte3,
				BitmapList = text
			};
		}
	}
	public class FaceWidgetImage : FaceWidget
	{
		[XmlAttribute]
		public string Bitmap { get; set; }

		public FaceWidgetImage()
		{
			base.Shape = 30;
		}

		public new static FaceWidgetImage Get(byte[] bin)
		{
			int dWord = (int)bin.GetDWord(0, 0u);
			int dWord2 = (int)bin.GetDWord(4);
			int word = bin.GetWord(8);
			int word2 = bin.GetWord(12);
			int word3 = bin.GetWord(16);
			int word4 = bin.GetWord(20);
			int @byte = bin.GetByte(28);
			uint dWord3 = bin.GetDWord(44);
			int dWord4 = (int)bin.GetByteArray(48u, dWord3).GetDWord(0, 0u);
			return new FaceWidgetImage
			{
				Shape = dWord2,
				Name = $"image_{dWord}",
				X = word,
				Y = word2,
				Width = word3,
				Height = word4,
				Alpha = @byte,
				Bitmap = ((dWord4 == -1) ? "" : $"img_{dWord4:D4}.png")
			};
		}
	}
	public class FaceWidgetImageCacheList : FaceWidget
	{
		[XmlAttribute]
		public string BitmapList { get; set; }

		public new static FaceWidgetImageCacheList Get(byte[] bin)
		{
			int dWord = (int)bin.GetDWord(0, 0u);
			int dWord2 = (int)bin.GetDWord(4);
			int word = bin.GetWord(8);
			int word2 = bin.GetWord(12);
			int word3 = bin.GetWord(16);
			int word4 = bin.GetWord(20);
			int word5 = bin.GetWord(24);
			int @byte = bin.GetByte(28);
			uint dWord3 = bin.GetDWord(44);
			byte[] byteArray = bin.GetByteArray(48u, dWord3);
			byteArray.GetByte(16);
			dWord3 -= 17;
			byteArray = byteArray.GetByteArray(17u, dWord3);
			string text = "img_00{";
			int num = -1;
			string text2 = "";
			do
			{
				num = (int)byteArray.GetDWord(0, 0u);
				text2 = $"{num:D2}";
				text += text2;
				dWord3 -= 4;
				if (dWord3 != 0)
				{
					text += ",";
					byteArray = byteArray.GetByteArray(4u, dWord3);
				}
			}
			while (dWord3 != 0);
			text += "}.png";
			return new FaceWidgetImageCacheList
			{
				Shape = dWord2,
				Name = $"imageCacheList_{dWord}",
				X = word,
				Y = word2,
				Width = word3,
				Height = word4,
				Alpha = @byte,
				DataSrcDisplay = word5,
				BitmapList = text
			};
		}
	}
	public class FaceWidgetImageList : FaceWidget
	{
		private int[] customValues;

		private bool? hasCustomValues;

		[XmlAttribute("Index_Src")]
		public string DataSrcIndex { get; set; }

		[XmlAttribute]
		public int DefaultIndex { get; set; }

		[XmlAttribute]
		public string BitmapList { get; set; }

		[XmlIgnore]
		public int[] CustomValues
		{
			get
			{
				if (customValues == null)
				{
					return new int[0];
				}
				return customValues;
			}
		}

		[XmlIgnore]
		public bool HasCustomValues
		{
			get
			{
				if (hasCustomValues.HasValue)
				{
					return hasCustomValues.Value;
				}
				hasCustomValues = false;
				if (string.IsNullOrEmpty(BitmapList))
				{
					return hasCustomValues.Value;
				}
				if (BitmapList.Length > 0)
				{
					string[] array = BitmapList.Split(new char[1] { '|' });
					if (array != null && array.Length != 0)
					{
						int[] array2 = new int[array.Length];
						for (int i = 0; i < array.Length; i++)
						{
							string[] array3 = array[i].Split(new char[1] { ':' });
							if (array3 == null || array3.Length == 0)
							{
								continue;
							}
							string text = array3[0].Replace("(", "").Replace(")", "");
							if (text.Length > 0)
							{
								array2[i] = int.Parse(text);
								if (array2[i] != i)
								{
									hasCustomValues = true;
								}
							}
							else
							{
								array2[i] = i;
							}
						}
						hasCustomValues = true;
						if (hasCustomValues.GetValueOrDefault())
						{
							customValues = array2;
							WidgetSize = (uint)(16 + array2.Length * 4);
						}
					}
				}
				return hasCustomValues.Value;
			}
		}

		[XmlIgnore]
		public int BitmapListHashCode
		{
			get
			{
				if (string.IsNullOrWhiteSpace(BitmapList))
				{
					return 0;
				}
				string[] source = BitmapList.Split(new char[1] { '|' });
				source = source.Select((string s) => s.Split(new char[1] { ':' })[1]).ToArray();
				return string.Join("", source).GetHashCode();
			}
		}

		public FaceWidgetImageList()
		{
			base.Shape = 31;
		}

		public new static FaceWidgetImageList Get(byte[] bin)
		{
			int dWord = (int)bin.GetDWord(0, 0u);
			int dWord2 = (int)bin.GetDWord(4);
			int word = bin.GetWord(8);
			int word2 = bin.GetWord(12);
			int word3 = bin.GetWord(16);
			int word4 = bin.GetWord(20);
			int word5 = bin.GetWord(24);
			int @byte = bin.GetByte(28);
			uint dWord3 = bin.GetDWord(44);
			byte[] byteArray = bin.GetByteArray(48u, dWord3);
			int byte2 = byteArray.GetByte(0);
			int byte3 = byteArray.GetByte(1);
			byteArray.GetByte(2);
			dWord3 -= 3;
			byteArray = byteArray.GetByteArray(3u, dWord3);
			string text = "";
			int num = -1;
			int num2 = 0;
			int num3 = 0;
			int num4 = 0;
			int num5 = 0;
			int num6 = 0;
			string text2 = "";
			string text3 = "";
			do
			{
				num = (int)byteArray.GetDWord(0, 0u);
				if (num == num2)
				{
					num3 = (int)byteArray.GetDWord(4);
					num4 = (int)byteArray.GetDWord(8);
					num5 = (int)byteArray.GetDWord(12);
					num6 = (int)byteArray.GetDWord(16);
					text3 = ((num3 != num4) ? (text3 + $",{num3}/{num4}") : (text3 + $",{num3}"));
					string arg = "";
					if (num5 != word || num6 != word2)
					{
						arg = $"[{num5},{num6}]";
					}
					text = text.Substring(0, text.Length - text2.Length);
					if (text.Length > 0)
					{
						text = text.Substring(0, text.Length - 1);
					}
					text2 = $"({text3}){arg}:img_{num:D4}.png";
				}
				else
				{
					num3 = (int)byteArray.GetDWord(4);
					num4 = (int)byteArray.GetDWord(8);
					num5 = (int)byteArray.GetDWord(12);
					num6 = (int)byteArray.GetDWord(16);
					text3 = "";
					text3 = ((num3 != num4) ? $"{num3}/{num4}" : $"{num3}");
					string arg2 = "";
					if (num5 != word || num6 != word2)
					{
						arg2 = $"[{num5},{num6}]";
					}
					text2 = $"({text3}){arg2}:img_{num:D4}.png";
				}
				text += text2;
				dWord3 -= 20;
				if (dWord3 != 0)
				{
					text += "|";
					byteArray = byteArray.GetByteArray(20u, dWord3);
				}
				num2 = num;
			}
			while (dWord3 != 0);
			return new FaceWidgetImageList
			{
				Shape = dWord2,
				Name = $"imageList_{dWord}",
				X = word,
				Y = word2,
				Width = word3,
				Height = word4,
				Alpha = @byte,
				DataSrcDisplay = word5,
				DataSrcIndex = byte3.ToString(),
				DefaultIndex = byte2,
				BitmapList = text,
				WidgetSize = 16u
			};
		}
	}
	public class FaceWidgetTextPlus : FaceWidget
	{
		[XmlAttribute]
		public int FontIndex { get; set; }

		[XmlAttribute]
		public string Color { get; set; }

		[XmlAttribute]
		public int MaxLength { get; set; }

		[XmlAttribute]
		public int Alignment { get; set; }

		[XmlAttribute]
		public string Data_Src_List { get; set; }

		[XmlAttribute]
		public string Format { get; set; }

		public new static FaceWidgetTextPlus Get(byte[] bin)
		{
			int dWord = (int)bin.GetDWord(0, 0u);
			int dWord2 = (int)bin.GetDWord(4);
			int word = bin.GetWord(8);
			int word2 = bin.GetWord(12);
			int word3 = bin.GetWord(16);
			int word4 = bin.GetWord(20);
			int @byte = bin.GetByte(28);
			uint dWord3 = bin.GetDWord(44);
			bin.GetByteArray(48u, dWord3);
			return new FaceWidgetTextPlus
			{
				Shape = dWord2,
				Name = $"textPlus_{dWord}",
				X = word,
				Y = word2,
				Width = word3,
				Height = word4,
				Alpha = @byte
			};
		}
	}
	public class Namespace
	{
		private const string ns = "xmlns:p3=\"http://www.w3.org/2001/XMLSchema-instance\" ";

		public static string Prepare(string src)
		{
			if (src.Length == 0)
			{
				return src;
			}
			if (src.Contains("xmlns:p3=\"http://www.w3.org/2001/XMLSchema-instance\" "))
			{
				return src;
			}
			int startIndex = 0;
			while ((startIndex = src.IndexOf("Shape", startIndex)) > 0)
			{
				string nsByTypeId = GetNsByTypeId(int.Parse(src.Substring(startIndex).Substring("Shape=\"".Length).Split(new char[1] { '"' })[0]));
				src = src.Insert(startIndex, nsByTypeId);
				startIndex += nsByTypeId.Length + "Shape".Length;
			}
			return src;
		}

		private static string GetNsByTypeId(int typeId)
		{
			return typeId switch
			{
				27 => "xmlns:p3=\"http://www.w3.org/2001/XMLSchema-instance\" p3:type=\"FaceWidgetAnalogClock\" ", 
				29 => "xmlns:p3=\"http://www.w3.org/2001/XMLSchema-instance\" p3:type=\"FaceWidgetCircleProgressPlus\" ", 
				30 => "xmlns:p3=\"http://www.w3.org/2001/XMLSchema-instance\" p3:type=\"FaceWidgetImage\" ", 
				31 => "xmlns:p3=\"http://www.w3.org/2001/XMLSchema-instance\" p3:type=\"FaceWidgetImageList\" ", 
				32 => "xmlns:p3=\"http://www.w3.org/2001/XMLSchema-instance\" p3:type=\"FaceWidgetDigitalNum\" ", 
				34 => "xmlns:p3=\"http://www.w3.org/2001/XMLSchema-instance\" p3:type=\"FaceWidgetContainer\" ", 
				42 => "xmlns:p3=\"http://www.w3.org/2001/XMLSchema-instance\" p3:type=\"FaceWidgetCircleProgressPlus\" ", 
				_ => "", 
			};
		}
	}
	public class WidgetFactory
	{
		public static FaceWidget Get(uint itemType, byte[] bin)
		{
			return itemType switch
			{
				27u => FaceWidgetAnalogClock.Get(bin), 
				29u => FaceWidgetCircleProgress.Get(bin), 
				42u => FaceWidgetCircleProgressPlus.Get(bin), 
				30u => FaceWidgetImage.Get(bin), 
				31u => FaceWidgetImageList.Get(bin), 
				32u => FaceWidgetDigitalNum.Get(bin), 
				33u => FaceWidgetTextPlus.Get(bin), 
				34u => FaceWidgetContainer.Get(bin), 
				39u => FaceWidgetConcatenate.Get(bin), 
				41u => FaceWidgetImageCacheList.Get(bin), 
				43u => FaceWidgetCircularGauge.Get(bin), 
				_ => FaceWidget.Get(bin), 
			};
		}
	}
	public enum WidgetType
	{
		Unknown,
		ImageNum,
		ImageList,
		Gauge,
		CircleProgress,
		LineProgress
	}
}
namespace XiaomiWatch.Common.Decompress
{
	internal class RedmiWatch5ActiveDecompressor : IDataDecompressor
	{
		public bool HasCompression => true;

		public byte[] Decompress(byte[] data)
		{
			throw new NotImplementedException();
		}

		public byte[] Decompress(byte[] data, int width, int height, uint type = 0u)
		{
			throw new NotImplementedException();
		}

		public byte[] GetHeader()
		{
			throw new NotImplementedException();
		}
	}
	public interface IDataDecompressor
	{
		bool HasCompression { get; }

		byte[] Decompress(byte[] data);

		byte[] Decompress(byte[] data, int width, int height, uint type = 0u);

		byte[] GetHeader();
	}
	public class PassDecompressor : IDataDecompressor
	{
		public bool HasCompression => false;

		public byte[] Decompress(byte[] data)
		{
			return data;
		}

		public byte[] Decompress(byte[] data, int width, int height, uint type = 0u)
		{
			return data;
		}

		public byte[] GetHeader()
		{
			return new byte[4];
		}
	}
	public class RedmiWatch3ActiveRgba565Decompressor : IDataDecompressor
	{
		public bool HasCompression => true;

		public byte[] Decompress(byte[] data)
		{
			throw new NotImplementedException();
		}

		public byte[] Decompress(byte[] data, int width, int height, uint type = 0u)
		{
			int num = width * 2 * height;
			if (data.Length == num)
			{
				return data.ReverseWord();
			}
			return (type & 0xFF) switch
			{
				3u => DecompressType3(data, width, height, (int)(type >> 8)), 
				2u => DecompressType2(data, width, height, (int)(type >> 8)), 
				_ => DecompressDefault(data, width, height), 
			};
		}

		private byte[] DecompressType3(byte[] data, int width, int height, int headerSize)
		{
			byte[] array = new byte[width * height];
			byte[] byteArray = data.GetByteArray(0, headerSize);
			byte[] byteArray2 = data.GetByteArray(headerSize, data.Length - headerSize);
			int word = byteArray.GetWord(0, 0);
			byteArray.GetWord(6);
			int word2 = byteArray.GetWord(8);
			byteArray.GetWord(10);
			int num = (word << 2) + 12;
			int num2 = 12;
			int num3 = 0;
			int num4 = 0;
			for (int i = 0; i < height; i++)
			{
				if (i < word2)
				{
					num4 += width;
					continue;
				}
				if (i > word2 + word)
				{
					num4 += width;
					continue;
				}
				int word3 = byteArray.GetWord(num2);
				ushort word4 = byteArray.GetWord(num2 + 2);
				int len = word4 - num3;
				byte[] byteArray3 = byteArray2.GetByteArray(num3, len);
				array.SetByteArray(num4 + word3, byteArray3);
				num4 += width;
				num3 = word4;
				num2 += 4;
				if (num2 >= num)
				{
					break;
				}
			}
			return array;
		}

		private byte[] DecompressType2(byte[] data, int width, int height, int headerSize)
		{
			int num = 3;
			byte[] array = new byte[width * num * height];
			byte[] byteArray = data.GetByteArray(0, headerSize);
			byte[] byteArray2 = data.GetByteArray(headerSize, data.Length - headerSize);
			int word = byteArray.GetWord(0, 0);
			byteArray.GetWord(6);
			int word2 = byteArray.GetWord(8);
			byteArray.GetWord(10);
			int num2 = (word << 2) + 12;
			int num3 = 12;
			int num4 = 0;
			int num5 = 0;
			for (int i = 0; i < height; i++)
			{
				if (i < word2)
				{
					num5 += width * 3;
					continue;
				}
				if (i > word2 + word)
				{
					num5 += width * 3;
					continue;
				}
				int word3 = byteArray.GetWord(num3);
				ushort word4 = byteArray.GetWord(num3 + 2);
				int num6 = word4 - num4;
				byte[] byteArray3 = byteArray2.GetByteArray(num4 * 3, num6 * 3);
				array.SetByteArray(num5 + word3 * 3, byteArray3);
				num5 += width * 3;
				num4 = word4;
				num3 += 4;
				if (num3 >= num2)
				{
					break;
				}
			}
			return array;
		}

		private byte[] DecompressDefault(byte[] data, int width, int height)
		{
			int num = 2;
			byte[] array = new byte[width * num * height];
			data.GetByteArray(0, height * 2);
			byte[] array2 = data.Skip(height * 2).ToArray();
			int num2 = 0;
			int num3 = 0;
			do
			{
				ushort word = array2.GetWord(num2);
				int @byte = array2.GetByte(num2 + 2);
				for (int i = 0; i < @byte; i++)
				{
					array.SetWord(num3, word);
					num3 += 2;
				}
				num2 += 3;
			}
			while (num2 < array2.Length);
			return array;
		}

		public byte[] GetHeader()
		{
			throw new NotImplementedException();
		}
	}
	public class RleDecoder
	{
		public static byte[] UncompressRLEv10(byte[] data, int destLen, byte recordSize = 4)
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
						array = data.GetByteArray(num, recordSize);
						for (int i = 0; i < b2; i++)
						{
							array2.SetByteArray(num2, array);
							num2 += recordSize;
						}
						num += recordSize;
					}
					else
					{
						b2 = (byte)(b & 0x7Fu);
						for (int j = 0; j < b2; j++)
						{
							array = data.GetByteArray(num, recordSize);
							array2.SetByteArray(num2, array);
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
				return array2;
			}
		}

		public static byte[] UncompressRLEv11(byte[] data, int destLen, byte recordSize = 4)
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
						array = data.GetByteArray(num, recordSize);
						for (int i = 0; i <= b2; i++)
						{
							array2.SetByteArray(num2, array);
							num2 += recordSize;
						}
						num += recordSize;
					}
					else
					{
						b2 = (byte)(b & 0x7Fu);
						for (int j = 0; j <= b2; j++)
						{
							array = data.GetByteArray(num, recordSize);
							array2.SetByteArray(num2, array);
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
				return array2;
			}
		}

		public static byte[] UncompressRLEvLVGL(byte[] data, int destLen)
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
						if (num >= data.Length - 1)
						{
							return array2;
						}
						b2 = (byte)(b & 0x7Fu);
						byte b3 = data[num];
						for (int i = 0; i < b2; i++)
						{
							array2[num2] = b3;
							num2++;
						}
						num++;
					}
					else
					{
						b2 = (byte)(b & 0x7Fu);
						array = data.GetByteArray(num, b2);
						array2.SetByteArray(num2, array);
						num2 += b2;
						num += b2;
					}
				}
				while (num < data.Length);
				return array2;
			}
			catch (Exception)
			{
				return array2;
			}
		}
	}
}
namespace XiaomiWatch.Common.Compress
{
	public interface IDataCompressor
	{
		bool HasCompression { get; }

		bool RequiredCompressWithParams { get; }

		byte[] Compress(byte[] data);

		byte[] Compress(byte[] data, int width, int height, uint type = 0u);

		byte[] GetHeader();
	}
	public class MiBand7ProRleCompressor : IDataCompressor
	{
		private bool isList;

		private bool withAlfa;

		public bool HasCompression => true;

		public bool RequiredCompressWithParams => false;

		public MiBand7ProRleCompressor(bool withAlfa, bool isList)
		{
			this.withAlfa = true;
			this.isList = isList;
		}

		public byte[] Compress(byte[] data)
		{
			if (data == null || data.Length == 0)
			{
				throw new ArgumentNullException("data");
			}
			byte[] data2 = new byte[8] { 224, 33, 165, 90, 0, 0, 0, 0 };
			data2.SetDWord(4, (data.Length << 4) | (withAlfa ? 4 : 2));
			byte[] array = RleEncoder.EncodeV11(data, withAlfa ? 4 : 2);
			byte[] array2 = data2.AppendZero(array.Length);
			array2.SetByteArray(8, array);
			return array2;
		}

		public byte[] Compress(byte[] data, int width, int height, uint type)
		{
			return Compress(data);
		}

		public byte[] GetHeader()
		{
			if (!isList)
			{
				return new byte[4] { 0, 8, 0, 0 };
			}
			return new byte[4] { 0, 0, 8, 0 };
		}
	}
	public class MiBand9RleCompressor : IDataCompressor
	{
		private bool isList;

		private bool noCompress;

		private bool withAlfa;

		public bool HasCompression => !noCompress;

		public bool RequiredCompressWithParams => false;

		public MiBand9RleCompressor(bool withAlfa, bool isList, bool noCompress = false)
		{
			this.withAlfa = true;
			this.isList = isList;
			this.noCompress = noCompress;
		}

		public byte[] Compress(byte[] data)
		{
			if (data == null || data.Length == 0)
			{
				throw new ArgumentNullException("data");
			}
			byte[] data2 = new byte[8] { 224, 33, 165, 90, 0, 0, 0, 0 };
			if (noCompress)
			{
				data2 = new byte[0];
			}
			data = PackRgbaToRgb565Alpha(data);
			if (!noCompress)
			{
				data2.SetDWord(4, (data.Length << 4) | 3);
			}
			byte[] array = null;
			array = ((!noCompress) ? RleEncoder.EncodeV10(data, 3) : data);
			data2 = data2.AppendZero(array.Length);
			data2.SetByteArray(8, array);
			return data2;
		}

		public byte[] Compress(byte[] data, int width, int height, uint type)
		{
			return Compress(data);
		}

		public byte[] GetHeader()
		{
			if (isList)
			{
				if (!withAlfa)
				{
					return new byte[4] { 3, 0, 4, 0 };
				}
				return new byte[4] { 6, 0, 4, 0 };
			}
			if (!withAlfa)
			{
				return new byte[4] { 3, 4, 0, 0 };
			}
			return new byte[4] { 6, 4, 0, 0 };
		}

		private byte[] PackRgbaToRgb565Alpha(byte[] pack)
		{
			if (pack == null)
			{
				return pack;
			}
			if (pack.Length == 0)
			{
				return pack;
			}
			byte[] array = new byte[pack.Length / 4 * 3];
			uint num = 0u;
			for (int i = 0; i < pack.Length; i += 4)
			{
				byte num2 = pack[i];
				byte b = pack[i + 1];
				byte b2 = pack[i + 2];
				byte b3 = pack[i + 3];
				ushort val = (ushort)((ushort)((double)(int)num2 * 31.0 / 255.0) | ((ushort)((double)(int)b * 63.0 / 255.0) << 5) | ((ushort)((double)(int)b2 * 31.0 / 255.0) << 11));
				array.SetWord(num, val);
				num += 2;
				array[num] = b3;
				num++;
			}
			return array;
		}
	}
	internal class RedmiWatch5ActiveCompressor : IDataCompressor
	{
		private bool isList;

		private bool noCompress;

		private bool withAlfa;

		private uint[] colorTable;

		private byte compressTypeUsed;

		public bool HasCompression => true;

		public bool RequiredCompressWithParams => true;

		public RedmiWatch5ActiveCompressor(bool withAlfa, bool isList, bool noCompress = false)
		{
			this.withAlfa = true;
			this.isList = isList;
			this.noCompress = noCompress;
		}

		public byte[] Compress(byte[] data)
		{
			throw new NotImplementedException();
		}

		public byte[] Compress(byte[] data, int width, int height, uint type = 0u)
		{
			colorTable = (from i in Enumerable.Range(0, data.Length / 4)
				select (uint)(data[i * 4] | (data[i * 4 + 1] << 8) | (data[i * 4 + 2] << 16) | (data[i * 4 + 3] << 24))).Distinct().ToArray();
			byte[] array = Array.Empty<byte>();
			if (isList)
			{
				return EncodeListDeflate(data, width, height);
			}
			return EncodeDeflate(data, width, height, type);
		}

		private byte[] EncodeDeflate(byte[] data, int width, int height, uint type)
		{
			compressTypeUsed = 1;
			_ = 2;
			_ = 4;
			byte[] array = new byte[24];
			byte[] array2 = new byte[8];
			byte[] inputData = ConvertToIndexed8Bit(data, colorTable);
			inputData = AddPadding(inputData, width, height, 1m);
			List<byte[]> list = DeflateEncoder.Encode(inputData, height);
			int val = array.Length - 8 + (colorTable.Length << 2) + array2.Length + list.Sum((byte[] c) => c.Length.GetDWordAligned());
			int val2 = array.Length - 8 + (colorTable.Length << 2) + array2.Length + list[0].Length.GetDWordAligned();
			array.SetDWord(0, width * height);
			array.SetDWord(8, val, 1u);
			array.SetDWord(12, 1124605952, 1u);
			array.SetWord(16, width, 1u);
			array.SetWord(18, height, 1u);
			array.SetDWord(20, colorTable.Length << 8);
			array2.SetWord(0, height, 1u);
			array2.SetWord(2, list.Count - 1, 1u);
			array2.SetDWord(4, val2, 1u);
			byte[] first = array.Concat(colorTable.SelectMany((uint color) => BitConverter.GetBytes(color))).ToArray();
			first = first.Concat(array2).ToArray();
			foreach (byte[] item in list)
			{
				first = first.Concat(item.AlignByDWord()).ToArray();
			}
			return first;
		}

		private byte[] EncodeListDeflate(byte[] data, int width, int height)
		{
			if (colorTable.Length > 256)
			{
				throw new ArgumentOutOfRangeException("Colors count is more than 256 pcs, unsupported now");
			}
			compressTypeUsed = 1;
			byte[] array = new byte[24];
			byte[] array2 = new byte[8];
			byte[] inputData = ConvertToIndexed8Bit(data, colorTable);
			inputData = AddPadding(inputData, width, height, 1m);
			List<byte[]> list = DeflateEncoder.Encode(inputData, height);
			int val = array.Length - 8 + (colorTable.Length << 2) + array2.Length + list.Sum((byte[] c) => c.Length.GetDWordAligned());
			int val2 = array.Length - 8 + (colorTable.Length << 2) + array2.Length + list[0].Length.GetDWordAligned();
			array.SetDWord(0, width * height);
			array.SetDWord(8, val, 1u);
			array.SetDWord(12, 1124605952, 1u);
			array.SetWord(16, width, 1u);
			array.SetWord(18, height, 1u);
			array.SetDWord(20, colorTable.Length << 8);
			array2.SetWord(0, height, 1u);
			array2.SetWord(2, list.Count - 1, 1u);
			array2.SetDWord(4, val2, 1u);
			byte[] first = array.Concat(colorTable.SelectMany((uint color) => BitConverter.GetBytes(color))).ToArray();
			first = first.Concat(array2).ToArray();
			foreach (byte[] item in list)
			{
				first = first.Concat(item.AlignByDWord()).ToArray();
			}
			return first;
		}

		private byte[] EncodeNoCompression(byte[] data, int width, int height)
		{
			if (colorTable.Length > 256)
			{
				throw new ArgumentOutOfRangeException("Colors count is more than 256 pcs, unsupported now");
			}
			compressTypeUsed = 0;
			byte[] array = new byte[12];
			byte[] array2 = ConvertToIndexed8Bit(data, colorTable);
			array.SetDWord(0, array2.Length);
			array.SetDWord(8, colorTable.Length);
			return array.Concat(colorTable.SelectMany((uint color) => BitConverter.GetBytes(color))).Concat(array2).ToArray();
		}

		private byte[] ConvertToIndexed8Bit(byte[] data, uint[] colorTable)
		{
			IEnumerable<uint> source = from i in Enumerable.Range(0, data.Length / 4)
				select (uint)(data[i * 4] | (data[i * 4 + 1] << 8) | (data[i * 4 + 2] << 16) | (data[i * 4 + 3] << 24));
			Dictionary<uint, byte> colorMap = colorTable.Select((uint color, int index) => new { color, index }).ToDictionary(x => x.color, x => (byte)x.index);
			return source.Select((uint pixel) => colorMap[pixel]).ToArray();
		}

		private byte[] AddPadding(byte[] inputData, int width, int height, decimal bytes = 3m)
		{
			int num = (int)Math.Ceiling((decimal)width * bytes);
			int num2 = (int)Math.Ceiling((decimal)width * bytes) + 1;
			byte[] array = new byte[num2 * height];
			if (inputData.Length < num * height)
			{
				inputData = inputData.Concat(new byte[height]).ToArray();
			}
			for (int i = 0; i < height; i++)
			{
				Array.Copy(inputData, i * num, array, 1 + i * num2, num);
			}
			return array;
		}

		public byte[] GetHeader()
		{
			if (isList)
			{
				if (compressTypeUsed == 0)
				{
					return new byte[4] { 16, 0, 0, 0 };
				}
				return new byte[4] { 40, 0, 12, 0 };
			}
			if (compressTypeUsed == 0)
			{
				return new byte[4] { 16, 0, 0, 0 };
			}
			return new byte[4] { 40, 12, 0, 0 };
		}
	}
	internal class MiBand7ProRleDecompressor : IDataDecompressor
	{
		public bool HasCompression => true;

		public byte[] Decompress(byte[] data)
		{
			throw new NotImplementedException();
		}

		public byte[] Decompress(byte[] data, int width, int height, uint type = 0u)
		{
			byte recordSize = (byte)(type & 0xFu);
			int destLen = (int)(type >> 4);
			return RleDecoder.UncompressRLEv11(data, destLen, recordSize);
		}

		public byte[] GetHeader()
		{
			throw new NotImplementedException();
		}
	}
	internal class MiBand8ProRleDecompressor : IDataDecompressor
	{
		public bool HasCompression => true;

		public byte[] Decompress(byte[] data)
		{
			throw new NotImplementedException();
		}

		public byte[] Decompress(byte[] data, int width, int height, uint type = 0u)
		{
			byte recordSize = (byte)(type & 0xFu);
			int destLen = (int)(type >> 4);
			return RleDecoder.UncompressRLEv10(data, destLen, recordSize);
		}

		public byte[] GetHeader()
		{
			throw new NotImplementedException();
		}
	}
	internal class MiBand9RleDecompressor : IDataDecompressor
	{
		public bool HasCompression => true;

		public byte[] Decompress(byte[] data)
		{
			throw new NotImplementedException();
		}

		public byte[] Decompress(byte[] data, int width, int height, uint type = 0u)
		{
			byte recordSize = (byte)(type & 0xFu);
			int destLen = (int)(type >> 4);
			return RleDecoder.UncompressRLEv10(data, destLen, recordSize);
		}

		public byte[] GetHeader()
		{
			throw new NotImplementedException();
		}
	}
	public class PassCompressor : IDataCompressor
	{
		public bool HasCompression => false;

		public bool RequiredCompressWithParams => false;

		public byte[] Compress(byte[] data)
		{
			return data;
		}

		public byte[] Compress(byte[] data, int width, int height, uint type)
		{
			return Compress(data);
		}

		public byte[] GetHeader()
		{
			return new byte[4];
		}
	}
	public class RedmiWatch2Rgba565Compressor : IDataCompressor
	{
		public bool HasCompression => false;

		public bool RequiredCompressWithParams => false;

		public byte[] Compress(byte[] data)
		{
			return RepackRgbaToRgb565(data);
		}

		public byte[] Compress(byte[] data, int width, int height, uint type)
		{
			return Compress(data);
		}

		public byte[] GetHeader()
		{
			return new byte[4] { 4, 0, 0, 0 };
		}

		private static byte[] RepackRgbaToRgb565(byte[] pack)
		{
			if (pack == null)
			{
				return pack;
			}
			if (pack.Length == 0)
			{
				return pack;
			}
			byte[] array = new byte[pack.Length / 2];
			byte[] array2 = new byte[pack.Length / 4];
			uint num = 0u;
			uint num2 = 0u;
			for (int i = 0; i < pack.Length; i += 4)
			{
				byte num3 = pack[i];
				byte b = pack[i + 1];
				byte b2 = pack[i + 2];
				byte b3 = pack[i + 3];
				ushort val = (ushort)((ushort)((double)(int)num3 * 31.0 / 255.0) | ((ushort)((double)(int)b * 63.0 / 255.0) << 5) | ((ushort)((double)(int)b2 * 31.0 / 255.0) << 11));
				array.SetWord(num, val);
				array2[num2] = b3;
				num += 2;
				num2++;
			}
			return array.Concat(array2).ToArray();
		}
	}
	public class MiBand8ProRleCompressor : IDataCompressor
	{
		private bool isList;

		private bool noCompress;

		private bool withAlfa;

		public bool HasCompression => !noCompress;

		public bool RequiredCompressWithParams => false;

		public MiBand8ProRleCompressor(bool withAlfa, bool isList, bool noCompress = false)
		{
			this.withAlfa = true;
			this.isList = isList;
			this.noCompress = noCompress;
		}

		public byte[] Compress(byte[] data)
		{
			if (data == null || data.Length == 0)
			{
				throw new ArgumentNullException("data");
			}
			byte[] data2 = new byte[8] { 224, 33, 165, 90, 0, 0, 0, 0 };
			if (noCompress)
			{
				data2 = new byte[0];
			}
			if (!withAlfa)
			{
				data = RepackRgbaToRgb565(data);
			}
			if (!noCompress)
			{
				data2.SetDWord(4, (data.Length << 4) | (withAlfa ? 4 : 2));
			}
			byte[] array = null;
			array = ((!noCompress) ? RleEncoder.EncodeV10(data, withAlfa ? 4 : 2) : data);
			data2 = data2.AppendZero(array.Length);
			data2.SetByteArray(8, array);
			return data2;
		}

		public byte[] Compress(byte[] data, int width, int height, uint type)
		{
			return Compress(data);
		}

		public byte[] GetHeader()
		{
			if (isList)
			{
				if (!withAlfa)
				{
					return new byte[4] { 3, 0, 4, 0 };
				}
				return new byte[4] { 0, 0, 4, 0 };
			}
			if (!withAlfa)
			{
				return new byte[4] { 3, 4, 0, 0 };
			}
			return new byte[4] { 0, 4, 0, 0 };
		}

		private byte[] RepackRgbaToRgb565(byte[] pack)
		{
			if (pack == null)
			{
				return pack;
			}
			if (pack.Length == 0)
			{
				return pack;
			}
			byte[] array = new byte[pack.Length / 2];
			byte[] array2 = new byte[pack.Length / 4];
			uint num = 0u;
			uint num2 = 0u;
			for (int i = 0; i < pack.Length; i += 4)
			{
				byte num3 = pack[i];
				byte b = pack[i + 1];
				byte b2 = pack[i + 2];
				byte b3 = pack[i + 3];
				ushort val = (ushort)((ushort)((double)(int)num3 * 31.0 / 255.0) | ((ushort)((double)(int)b * 63.0 / 255.0) << 5) | ((ushort)((double)(int)b2 * 31.0 / 255.0) << 11));
				array.SetWord(num, val);
				array2[num2] = b3;
				num += 2;
				num2++;
			}
			return array;
		}
	}
	public class RedmiWatch3ActiveRgba565Compressor : IDataCompressor
	{
		public bool HasCompression => true;

		public bool RequiredCompressWithParams => true;

		public byte[] Compress(byte[] data)
		{
			throw new NotImplementedException();
		}

		public byte[] Compress(byte[] data, int width, int height, uint type = 0u)
		{
			return (type & 0xFF) switch
			{
				3u => CompressType3(data, width, height, (int)(type >> 8)), 
				2u => CompressType2(data, width, height, (int)(type >> 8)), 
				_ => CompressDefault(data, width, height), 
			};
		}

		private byte[] CompressType3(byte[] data, int width, int height, int offset)
		{
			int num = 4;
			int num2 = width * num;
			int num3 = num2 * height;
			RW3ActiveImageInfo imageInfo = RW3ActiveImageHelper.GetImageInfo(data, width, height, alphaOnly: true);
			int imageCount = imageInfo.ImageCount;
			byte[] array = new byte[imageInfo.ImageCount * imageInfo.ImageHeaderItemSize];
			int imageHeaderItemSize = imageInfo.ImageHeaderItemSize;
			for (int j = 0; j < imageCount; j++)
			{
				byte[] byteArray = data.GetByteArray(j * num3, num3);
				imageInfo = RW3ActiveImageHelper.GetImageInfo(byteArray, width, height, alphaOnly: true);
				array.SetWord(j * imageHeaderItemSize, imageInfo.MaxColumnLength);
				array.SetWord(j * imageHeaderItemSize + 6, imageInfo.AlignX);
				array.SetWord(j * imageHeaderItemSize + 8, imageInfo.AlignY);
				array.SetWord(j * imageHeaderItemSize + 10, imageInfo.MaxRowLength);
				int num4 = 0;
				int num5 = 0;
				int num6 = 0;
				byte[] array2 = Array.Empty<byte>();
				for (int k = imageInfo.AlignY; k < imageInfo.MaxColumnLength + imageInfo.AlignY; k++)
				{
					byte[] lineBytes = byteArray.GetByteArray(k * num2, num2);
					byte[] source = (from c in (from i in Enumerable.Range(0, lineBytes.Length / 4)
							select BitConverter.ToUInt32(lineBytes, i * 4)).ToArray()
						select (byte)(c >> 24)).ToArray();
					int num7 = source.TakeWhile((byte value) => value == 0).Count();
					int num8 = source.Reverse().TakeWhile((byte value) => value == 0).Count();
					if (num7 == width || num8 == width)
					{
						num7 = 0;
						num8 = 0;
					}
					int num9 = num7;
					int num10 = width - num9 - num8;
					if (num10 < 0)
					{
						throw new Exception($"Error in compression: {width}/{num9}/{num8}");
					}
					byte[] array3 = source.Skip(num7).Take(num10).ToArray();
					num4 = array2.Length;
					array2 = array2.AppendZero(array3.Length);
					array2.SetByteArray(num4, array3);
					num5 += num10;
					array.SetWord(j * imageHeaderItemSize + 12 + num6 * 4, num9);
					array.SetWord(j * imageHeaderItemSize + 12 + num6 * 4 + 2, num5);
					num6++;
				}
				int val = offset + array.Length;
				array.SetDWord(j * imageHeaderItemSize + 2, val);
				num4 = array.Length;
				array = array.AppendZero(array2.Length);
				array.SetByteArray(num4, array2);
			}
			return array;
		}

		private byte[] CompressType2(byte[] data, int width, int height, int offset)
		{
			int num = 4;
			int num2 = width * num;
			int num3 = num2 * height;
			RW3ActiveImageInfo imageInfo = RW3ActiveImageHelper.GetImageInfo(data, width, height);
			int imageCount = imageInfo.ImageCount;
			byte[] array = new byte[imageInfo.ImageCount * imageInfo.ImageHeaderItemSize];
			int imageHeaderItemSize = imageInfo.ImageHeaderItemSize;
			for (int j = 0; j < imageCount; j++)
			{
				byte[] byteArray = data.GetByteArray(j * num3, num3);
				imageInfo = RW3ActiveImageHelper.GetImageInfo(byteArray, width, height);
				array.SetWord(j * imageHeaderItemSize, imageInfo.MaxColumnLength);
				array.SetWord(j * imageHeaderItemSize + 6, imageInfo.AlignX);
				array.SetWord(j * imageHeaderItemSize + 8, imageInfo.AlignY);
				array.SetWord(j * imageHeaderItemSize + 10, imageInfo.MaxRowLength);
				int num4 = 0;
				int num5 = 0;
				int num6 = 0;
				byte[] array2 = Array.Empty<byte>();
				for (int k = imageInfo.AlignY; k < imageInfo.MaxColumnLength + imageInfo.AlignY; k++)
				{
					byte[] lineBytes = byteArray.GetByteArray(k * num2, num2);
					uint[] source = (from i in Enumerable.Range(0, lineBytes.Length / 4)
						select BitConverter.ToUInt32(lineBytes, i * 4)).ToArray();
					int num7 = source.TakeWhile((uint value) => value == 0).Count();
					int num8 = source.Reverse().TakeWhile((uint value) => value == 0).Count();
					if (num7 == num8)
					{
						num7 = 0;
						num8 = 0;
					}
					int num9 = num7;
					int num10 = width - num9 - num8;
					if (num10 < 0)
					{
						throw new Exception($"Error in compression: {width}/{num9}/{num8}");
					}
					byte[] array3 = RepackRgbaToRgba565(source.Skip(num7).Take(num10).SelectMany(BitConverter.GetBytes)
						.ToArray());
					num4 = array2.Length;
					array2 = array2.AppendZero(array3.Length);
					array2.SetByteArray(num4, array3);
					num5 += num10;
					array.SetWord(j * imageHeaderItemSize + 12 + num6 * 4, num9);
					array.SetWord(j * imageHeaderItemSize + 12 + num6 * 4 + 2, num5);
					num6++;
				}
				int val = offset + array.Length;
				array.SetDWord(j * imageHeaderItemSize + 2, val);
				num4 = array.Length;
				array = array.AppendZero(array2.Length);
				array.SetByteArray(num4, array2);
			}
			return array;
		}

		private byte[] CompressDefault(byte[] dataRGBA, int width, int height)
		{
			byte[] array = new byte[height * 2];
			byte[] array2 = Array.Empty<byte>();
			byte[] data = RepackRgbaToRgb565(dataRGBA);
			int num = 0;
			int num2 = 0;
			for (int i = 0; i < height; i++)
			{
				int num3 = 0;
				ushort num4 = 0;
				for (int j = 0; j < width; j++)
				{
					int offset = j * 2 + i * width * 2;
					ushort word = data.GetWord(offset);
					if (num3 > 0 && (word != num4 || num3 >= 255))
					{
						array2 = array2.AppendZero(3);
						array2.SetWord(num, num4);
						array2[num + 2] = (byte)num3;
						num += 3;
						num3 = 0;
					}
					num4 = word;
					num3++;
				}
				if (num3 > 0)
				{
					array2 = array2.AppendZero(3);
					array2.SetWord(num, num4);
					array2[num + 2] = (byte)num3;
					num += 3;
				}
				ushort val = (ushort)(array2.Length / 3);
				array.SetWord(num2, val, 1u);
				num2 += 2;
			}
			return array.Concat(array2).ToArray();
		}

		private static byte[] RepackRgbaToRgb565(byte[] pack)
		{
			if (pack == null)
			{
				return pack;
			}
			if (pack.Length == 0)
			{
				return pack;
			}
			byte[] array = new byte[pack.Length / 2];
			uint num = 0u;
			for (int i = 0; i < pack.Length; i += 4)
			{
				byte num2 = pack[i];
				byte b = pack[i + 1];
				byte b2 = pack[i + 2];
				_ = pack[i + 3];
				ushort val = (ushort)((ushort)((double)(int)num2 * 31.0 / 255.0) | ((ushort)((double)(int)b * 63.0 / 255.0) << 5) | ((ushort)((double)(int)b2 * 31.0 / 255.0) << 11));
				array.SetWord(num, val);
				num += 2;
			}
			return array;
		}

		private static byte[] RepackRgbaToRgba565(byte[] pack)
		{
			if (pack == null)
			{
				return pack;
			}
			if (pack.Length == 0)
			{
				return pack;
			}
			byte[] array = new byte[pack.Length / 4 * 3];
			uint num = 0u;
			for (int i = 0; i < pack.Length; i += 4)
			{
				byte num2 = pack[i];
				byte b = pack[i + 1];
				byte b2 = pack[i + 2];
				byte b3 = pack[i + 3];
				ushort val = (ushort)((ushort)((double)(int)num2 * 31.0 / 255.0) | ((ushort)((double)(int)b * 63.0 / 255.0) << 5) | ((ushort)((double)(int)b2 * 31.0 / 255.0) << 11));
				array.SetWord(num, val);
				array[num + 2] = b3;
				num += 3;
			}
			return array;
		}

		public byte[] GetHeader()
		{
			return Array.Empty<byte>();
		}
	}
	public class RedmiWatch3RleCompressor : IDataCompressor
	{
		private bool isList;

		private bool noCompress;

		private bool withAlfa;

		public bool HasCompression => !noCompress;

		public bool RequiredCompressWithParams => false;

		public RedmiWatch3RleCompressor(bool withAlfa, bool isList, bool noCompress = false)
		{
			this.withAlfa = withAlfa;
			this.isList = isList;
			this.noCompress = noCompress;
		}

		public byte[] Compress(byte[] data)
		{
			if (data == null || data.Length == 0)
			{
				throw new ArgumentNullException("data");
			}
			byte[] data2 = new byte[8] { 224, 33, 165, 90, 0, 0, 0, 0 };
			if (noCompress)
			{
				data2 = new byte[0];
			}
			if (!withAlfa)
			{
				data = RepackRgbaToRgb565(data);
			}
			if (!noCompress)
			{
				data2.SetDWord(4, (data.Length << 4) | (withAlfa ? 4 : 2));
			}
			byte[] array = null;
			array = ((!noCompress) ? RleEncoder.EncodeV10(data, withAlfa ? 4 : 2) : data);
			data2 = data2.AppendZero(array.Length);
			data2.SetByteArray(8, array);
			return data2;
		}

		public byte[] Compress(byte[] data, int width, int height, uint type)
		{
			return Compress(data);
		}

		public byte[] GetHeader()
		{
			if (isList)
			{
				if (!withAlfa)
				{
					return new byte[4] { 3, 0, 4, 0 };
				}
				return new byte[4] { 0, 0, 4, 0 };
			}
			if (!withAlfa)
			{
				return new byte[4] { 3, 4, 0, 0 };
			}
			return new byte[4] { 0, 4, 0, 0 };
		}

		private byte[] RepackRgbaToRgb565(byte[] pack)
		{
			if (pack == null)
			{
				return pack;
			}
			if (pack.Length == 0)
			{
				return pack;
			}
			byte[] array = new byte[pack.Length / 2];
			byte[] array2 = new byte[pack.Length / 4];
			uint num = 0u;
			uint num2 = 0u;
			for (int i = 0; i < pack.Length; i += 4)
			{
				byte num3 = pack[i];
				byte b = pack[i + 1];
				byte b2 = pack[i + 2];
				byte b3 = pack[i + 3];
				ushort val = (ushort)((ushort)((double)(int)num3 * 31.0 / 255.0) | ((ushort)((double)(int)b * 63.0 / 255.0) << 5) | ((ushort)((double)(int)b2 * 31.0 / 255.0) << 11));
				array.SetWord(num, val);
				array2[num2] = b3;
				num += 2;
				num2++;
			}
			return array;
		}
	}
	public class RleEncoder
	{
		private const int MinLen = 4;

		private const int MaxLen = 127;

		public static byte[] EncodeV10(byte[] source, int bytes = 2)
		{
			return bytes switch
			{
				4 => EncodeV10_4(source), 
				3 => EncodeV10_3(source), 
				2 => EncodeV10_2(source), 
				1 => EncodeV10_1(source), 
				_ => throw new NotSupportedException($"Encoding size: {bytes} is not supported"), 
			};
		}

		public static byte[] EncodeV11(byte[] source, int bytes = 2)
		{
			if (bytes != 4)
			{
				return EncodeV11_2(source);
			}
			return EncodeV11_4(source);
		}

		private static byte[] EncodeV10_5(byte[] source)
		{
			List<byte> list = new List<byte>();
			for (int i = 0; i < source.Length; i += 4)
			{
				byte b = 4;
				while (b < 127 && i + 4 < source.Length && source[i] == source[i + 4] && source[i + 1] == source[i + 5] && source[i + 2] == source[i + 6] && source[i + 3] == source[i + 7])
				{
					b = (byte)(b + 4);
					i += 4;
				}
				if (b == 4)
				{
					b = (byte)(b | 0x80u);
				}
				list.Add(b);
				list.Add(source[i]);
				list.Add(source[i + 1]);
				list.Add(source[i + 2]);
				list.Add(source[i + 3]);
			}
			return list.ToArray();
		}

		private static byte[] EncodeV10_4(byte[] source)
		{
			List<byte> list = new List<byte>();
			for (int i = 0; i < source.Length; i += 4)
			{
				byte b = 1;
				while (b < 127 && i + 4 < source.Length && source[i] == source[i + 4] && source[i + 1] == source[i + 5] && source[i + 2] == source[i + 6] && source[i + 3] == source[i + 7])
				{
					b = (byte)(b + 1);
					i += 4;
				}
				if (b == 1)
				{
					b = (byte)(b | 0x80u);
				}
				list.Add(b);
				list.Add(source[i]);
				list.Add(source[i + 1]);
				list.Add(source[i + 2]);
				list.Add(source[i + 3]);
			}
			return list.ToArray();
		}

		private static byte[] EncodeV10_3(byte[] source)
		{
			List<byte> list = new List<byte>();
			for (int i = 0; i < source.Length; i += 3)
			{
				byte b = 1;
				while (b < 127 && i + 3 < source.Length && source[i] == source[i + 3] && source[i + 1] == source[i + 4] && source[i + 2] == source[i + 5])
				{
					b = (byte)(b + 1);
					i += 3;
				}
				if (b == 1)
				{
					b = (byte)(b | 0x80u);
				}
				list.Add(b);
				list.Add(source[i]);
				list.Add(source[i + 1]);
				list.Add(source[i + 2]);
			}
			return list.ToArray();
		}

		private static byte[] EncodeV10_2(byte[] source)
		{
			List<byte> list = new List<byte>();
			for (int i = 0; i < source.Length; i += 2)
			{
				byte b = 1;
				while (b < 127 && i + 2 < source.Length && source[i] == source[i + 2] && source[i + 1] == source[i + 3])
				{
					b = (byte)(b + 1);
					i += 2;
				}
				if (b == 1)
				{
					b = (byte)(b | 0x80u);
				}
				list.Add(b);
				list.Add(source[i]);
				list.Add(source[i + 1]);
			}
			return list.ToArray();
		}

		private static byte[] EncodeV10_1(byte[] source)
		{
			List<byte> list = new List<byte>();
			for (int i = 0; i < source.Length; i++)
			{
				byte b = 1;
				while (b < 127 && i + 1 < source.Length && source[i] == source[i + 1])
				{
					b = (byte)(b + 1);
					i++;
				}
				if (b == 1)
				{
					b = (byte)(b | 0x80u);
				}
				list.Add(b);
				list.Add(source[i]);
			}
			return list.ToArray();
		}

		private static byte[] EncodeV11_4(byte[] source)
		{
			List<byte> list = new List<byte>();
			for (int i = 0; i < source.Length; i += 4)
			{
				byte b = 1;
				while (b <= 127 && i + 4 < source.Length && source[i] == source[i + 4] && source[i + 1] == source[i + 5] && source[i + 2] == source[i + 6] && source[i + 3] == source[i + 7])
				{
					b = (byte)(b + 1);
					i += 4;
				}
				b = (byte)(b - 1);
				if (b > 0)
				{
					b = (byte)(b | 0x80u);
				}
				list.Add(b);
				list.Add(source[i]);
				list.Add(source[i + 1]);
				list.Add(source[i + 2]);
				list.Add(source[i + 3]);
			}
			return list.ToArray();
		}

		private static byte[] EncodeV11_2(byte[] source)
		{
			List<byte> list = new List<byte>();
			for (int i = 0; i < source.Length; i += 2)
			{
				byte b = 1;
				while (b < 127 && i + 2 < source.Length && source[i] == source[i + 2] && source[i + 1] == source[i + 3])
				{
					b = (byte)(b + 1);
					i += 2;
				}
				b = (byte)(b - 1);
				if (b > 0)
				{
					b = (byte)(b | 0x80u);
				}
				list.Add(b);
				list.Add(source[i]);
				list.Add(source[i + 1]);
			}
			return list.ToArray();
		}

		public static byte[] EncodeLVGL(byte[] source, byte bytes = 1)
		{
			List<byte> list = new List<byte>();
			List<byte> list2 = new List<byte>();
			for (int i = 0; i < source.Length; i++)
			{
				bool flag = false;
				byte b = 1;
				while (i + 1 < source.Length)
				{
					list2.Add(source[i]);
					if (source[i] != source[i + 1])
					{
						break;
					}
					i++;
					b = (byte)(b + 1);
					if (b > 4)
					{
						list2 = list2.Take(list2.Count - 4).ToList();
						if (list2.Count > 0)
						{
							foreach (byte[] item in list2.ToArray().Split(127))
							{
								list.Add((byte)((uint)item.Length | 0x80u));
								list.AddRange(item);
							}
						}
						list2.Clear();
					}
					if (b == 127)
					{
						list.Add(127);
						list.Add(source[i]);
						flag = true;
						list2.Clear();
						break;
					}
				}
				if (flag || b < 4)
				{
					continue;
				}
				if (b == 1)
				{
					b = (byte)(b | 0x80u);
				}
				list2 = list2.Take(list2.Count - 4).ToList();
				if (list2.Count > 0)
				{
					foreach (byte[] item2 in list2.ToArray().Split(127))
					{
						list.Add((byte)((uint)item2.Length | 0x80u));
						list.AddRange(item2);
					}
				}
				list2.Clear();
				list.Add(b);
				list.Add(source[i]);
			}
			return list.ToArray();
		}
	}
	public class RW3ActiveImageHelper
	{
		public static RW3ActiveImageInfo GetImageInfo(byte[] bmp, int width, int height, bool alphaOnly = false)
		{
			int num = 4;
			int num2 = width * num * height;
			int num3 = width * num;
			int num4 = bmp.Length / num2;
			int num5 = width;
			int num6 = height;
			int num7 = width;
			int num8 = height;
			for (int i = 0; i < num4; i++)
			{
				byte[] byteArray = bmp.GetByteArray(i * num2, num2);
				int num9 = 0;
				int num10 = 0;
				int num11 = 0;
				int num12 = 0;
				for (int j = 0; j < height; j++)
				{
					bool flag = true;
					for (int k = 0; k < width; k++)
					{
						uint num13 = byteArray.GetDWord(j * num3 + k * num);
						if (alphaOnly)
						{
							num13 >>= 24;
						}
						if (num13 != 0)
						{
							flag = false;
							break;
						}
					}
					if (!flag)
					{
						break;
					}
					num9++;
				}
				for (int num14 = height - 1; num14 >= 0; num14--)
				{
					bool flag2 = true;
					for (int l = 0; l < width; l++)
					{
						uint num15 = byteArray.GetDWord(num14 * num3 + l * num);
						if (alphaOnly)
						{
							num15 >>= 24;
						}
						if (num15 != 0)
						{
							flag2 = false;
							break;
						}
					}
					if (!flag2)
					{
						break;
					}
					num10++;
				}
				for (int m = 0; m < width; m++)
				{
					bool flag3 = true;
					for (int n = 0; n < height; n++)
					{
						uint num16 = byteArray.GetDWord(n * num3 + m * num);
						if (alphaOnly)
						{
							num16 >>= 24;
						}
						if (num16 != 0)
						{
							flag3 = false;
							break;
						}
					}
					if (!flag3)
					{
						break;
					}
					num11++;
				}
				for (int num17 = width - 1; num17 >= 0; num17--)
				{
					bool flag4 = true;
					for (int num18 = 0; num18 < height; num18++)
					{
						uint num19 = byteArray.GetDWord(num18 * num3 + num17 * num);
						if (alphaOnly)
						{
							num19 >>= 24;
						}
						if (num19 != 0)
						{
							flag4 = false;
							break;
						}
					}
					if (!flag4)
					{
						break;
					}
					num12++;
				}
				if (num5 > num11)
				{
					num5 = num11;
				}
				if (num6 > num9)
				{
					num6 = num9;
				}
				if (num7 > num12)
				{
					num7 = num12;
				}
				if (num8 > num10)
				{
					num8 = num10;
				}
			}
			int maxRowLength = width - num7 - num5;
			int num20 = height - num8 - num6;
			int dWordAligned = (12 + (num20 << 2)).GetDWordAligned();
			return new RW3ActiveImageInfo
			{
				AlignX = num5,
				AlignY = num6,
				MaxRowLength = maxRowLength,
				MaxColumnLength = num20,
				ImageHeaderItemSize = dWordAligned,
				ImageCount = num4
			};
		}
	}
	public class RW3ActiveImageInfo
	{
		public int AlignX { get; set; }

		public int AlignY { get; set; }

		public int MaxRowLength { get; set; }

		public int MaxColumnLength { get; set; }

		public int ImageHeaderItemSize { get; set; }

		public int ImageCount { get; set; }
	}
	public class ImageCompressFactory
	{
		public static IDataDecompressor GetDecompressor(WatchType deviceType, bool withAlfa = false, bool isList = false, bool noCompress = false)
		{
			switch (deviceType)
			{
			case WatchType.RedmiWatch5Active:
			case WatchType.RedmiWatch5Lite:
				return new RedmiWatch5ActiveDecompressor();
			case WatchType.RedmiWatch3Active:
				return new RedmiWatch3ActiveRgba565Decompressor();
			case WatchType.MiBand9:
				return new MiBand9RleDecompressor();
			case WatchType.RedmiWatch2:
			case WatchType.MiBand7Pro:
			case WatchType.RedmiBandPro:
			case WatchType.RedmiWatch2Lite:
				return new MiBand7ProRleDecompressor();
			case WatchType.RedmiWatch3:
			case WatchType.MiBand8:
			case WatchType.MiBand8Pro:
			case WatchType.MiWatchS3:
			case WatchType.RedmiWatch4:
			case WatchType.MiBand9Pro:
			case WatchType.MiWatchS4:
			case WatchType.RedmiWatch5:
				return new MiBand8ProRleDecompressor();
			default:
				return new PassDecompressor();
			}
		}

		public static IDataCompressor GetCompressor(WatchType deviceType, bool withAlfa, bool isList = false, bool noCompress = false)
		{
			switch (deviceType)
			{
			case WatchType.RedmiWatch5Active:
			case WatchType.RedmiWatch5Lite:
				return new RedmiWatch5ActiveCompressor(withAlfa, isList, noCompress);
			case WatchType.RedmiWatch2:
			case WatchType.RedmiBandPro:
			case WatchType.RedmiWatch2Lite:
				return new RedmiWatch2Rgba565Compressor();
			case WatchType.RedmiWatch3Active:
				return new RedmiWatch3ActiveRgba565Compressor();
			case WatchType.RedmiWatch3:
			case WatchType.MiBand8:
				return new RedmiWatch3RleCompressor(withAlfa, isList, noCompress);
			case WatchType.MiBand8Pro:
			case WatchType.MiWatchS3:
			case WatchType.RedmiWatch4:
			case WatchType.MiBand9Pro:
			case WatchType.MiWatchS4:
			case WatchType.RedmiWatch5:
				return new MiBand8ProRleCompressor(withAlfa, isList, noCompress);
			case WatchType.MiBand9:
				return new MiBand9RleCompressor(withAlfa: true, isList, noCompress);
			case WatchType.MiBand7Pro:
				return new MiBand7ProRleCompressor(withAlfa, isList);
			default:
				return new PassCompressor();
			}
		}

		public static IDataCompressor GetCompressor(WatchType deviceType, string name, bool withAlfa, bool isList = false, bool noCompress = false)
		{
			noCompress = name.ToLower().EndsWith("_nocompress");
			return GetCompressor(deviceType, withAlfa, isList, noCompress);
		}
	}
}
namespace XiaomiWatch.Common.Compress.Deflate
{
	internal class DeflateEncoder
	{
		internal static List<byte[]> Encode(byte[] uncompressed, int height)
		{
			byte[] array = new byte[uncompressed.Length];
			byte[] array2 = new byte[256];
			List<byte[]> list = new List<byte[]>();
			MultiPartDeflater multiPartDeflater = new MultiPartDeflater();
			multiPartDeflater.SetInput(uncompressed);
			while (!multiPartDeflater.NeedsInput())
			{
				(int, int) deflateOutput = multiPartDeflater.GetDeflateOutput(array2, array);
				int len = multiPartDeflater.Finish();
				array2 = array2.GetByteArray(0, deflateOutput.Item1);
				list.Add(array2);
				array = array.GetByteArray(0, len);
				array = array.ShiftLeft(3);
				array[0] |= 5;
				list.Add(array);
			}
			return list;
		}
	}
	internal enum BlockType
	{
		Uncompressed,
		Static,
		Dynamic
	}
	public enum CompressionMode
	{
		Decompress,
		Compress
	}
	internal class CopyEncoder
	{
		private const int PaddingSize = 5;

		private const int MaxUncompressedBlockSize = 65536;

		public void GetBlock(DeflateInput input, OutputBuffer output, bool isFinal)
		{
			int num = 0;
			if (input != null)
			{
				num = Math.Min(input.Count, output.FreeBytes - 5 - output.BitsInBuffer);
				if (num > 65531)
				{
					num = 65531;
				}
			}
			if (isFinal)
			{
				output.WriteBits(3, 1u);
			}
			else
			{
				output.WriteBits(3, 0u);
			}
			output.FlushBits();
			WriteLenNLen((ushort)num, output);
			if (input != null && num > 0)
			{
				output.WriteBytes(input.Buffer, input.StartIndex, num);
				input.ConsumeBytes(num);
			}
		}

		private void WriteLenNLen(ushort len, OutputBuffer output)
		{
			output.WriteUInt16(len);
			ushort value = (ushort)(~len);
			output.WriteUInt16(value);
		}
	}
	internal class DeflateInput
	{
		internal struct InputState
		{
			internal int count;

			internal int startIndex;
		}

		private byte[] buffer;

		private int count;

		private int startIndex;

		internal byte[] Buffer
		{
			get
			{
				return buffer;
			}
			set
			{
				buffer = value;
			}
		}

		internal int Count
		{
			get
			{
				return count;
			}
			set
			{
				count = value;
			}
		}

		internal int StartIndex
		{
			get
			{
				return startIndex;
			}
			set
			{
				startIndex = value;
			}
		}

		internal void ConsumeBytes(int n)
		{
			startIndex += n;
			count -= n;
		}

		internal InputState DumpState()
		{
			InputState result = default(InputState);
			result.count = count;
			result.startIndex = startIndex;
			return result;
		}

		internal void RestoreState(InputState state)
		{
			count = state.count;
			startIndex = state.startIndex;
		}
	}
	public class MultiPartDeflater : IDeflater, IDisposable
	{
		private enum DeflaterState
		{
			NotStarted,
			SlowDownForIncompressible1,
			SlowDownForIncompressible2,
			StartingSmallData,
			CompressThenCheck,
			CheckingForIncompressible,
			HandlingSmallData
		}

		private const int DefaultBufferSize = 8192;

		private const int MinBlockSize = 256;

		private const int MaxHeaderFooterGoo = 120;

		private const int CleanCopySize = 8072;

		private const double BadCompressionThreshold = 1.0;

		private FastEncoder deflateEncoder;

		private CopyEncoder copyEncoder;

		private DeflateInput input;

		private OutputBuffer output;

		private OutputBuffer outputHuffmanTree;

		private DeflaterState processingState;

		private DeflateInput inputFromHistory;

		public MultiPartDeflater()
		{
			deflateEncoder = new FastEncoder();
			copyEncoder = new CopyEncoder();
			input = new DeflateInput();
			output = new OutputBuffer();
			outputHuffmanTree = new OutputBuffer(256);
			processingState = DeflaterState.NotStarted;
		}

		public bool NeedsInput()
		{
			if (input.Count == 0)
			{
				return deflateEncoder.BytesInHistory == 0;
			}
			return false;
		}

		public void SetInput(byte[] inputBuffer)
		{
			int num = inputBuffer.Length;
			input.Buffer = inputBuffer;
			input.Count = num;
			input.StartIndex = 0;
			if (num > 0 && num < 256)
			{
				switch (processingState)
				{
				case DeflaterState.NotStarted:
				case DeflaterState.CheckingForIncompressible:
					processingState = DeflaterState.StartingSmallData;
					break;
				case DeflaterState.CompressThenCheck:
					processingState = DeflaterState.HandlingSmallData;
					break;
				}
			}
		}

		public (int huffman, int data) GetDeflateOutput(byte[] huffmanBuffer, byte[] outputBuffer)
		{
			output.UpdateBuffer(outputBuffer);
			outputHuffmanTree.UpdateBuffer(huffmanBuffer);
			switch (processingState)
			{
			case DeflaterState.NotStarted:
			{
				DeflateInput.InputState state3 = input.DumpState();
				OutputBuffer.BufferState state4 = output.DumpState();
				deflateEncoder.GetBlockHeader(outputHuffmanTree);
				deflateEncoder.GetCompressedData(input, output);
				if (!UseCompressed(deflateEncoder.LastCompressionRatio))
				{
					input.RestoreState(state3);
					output.RestoreState(state4);
					copyEncoder.GetBlock(input, output, isFinal: false);
					FlushInputWindows();
					processingState = DeflaterState.CheckingForIncompressible;
				}
				else
				{
					processingState = DeflaterState.CompressThenCheck;
				}
				break;
			}
			case DeflaterState.CompressThenCheck:
				deflateEncoder.GetCompressedData(input, output);
				if (!UseCompressed(deflateEncoder.LastCompressionRatio))
				{
					processingState = DeflaterState.SlowDownForIncompressible1;
					inputFromHistory = deflateEncoder.UnprocessedInput;
				}
				break;
			case DeflaterState.SlowDownForIncompressible1:
				deflateEncoder.GetBlockFooter(output);
				processingState = DeflaterState.SlowDownForIncompressible2;
				goto case DeflaterState.SlowDownForIncompressible2;
			case DeflaterState.SlowDownForIncompressible2:
				if (inputFromHistory.Count > 0)
				{
					copyEncoder.GetBlock(inputFromHistory, output, isFinal: false);
				}
				if (inputFromHistory.Count == 0)
				{
					deflateEncoder.FlushInput();
					processingState = DeflaterState.CheckingForIncompressible;
				}
				break;
			case DeflaterState.CheckingForIncompressible:
			{
				DeflateInput.InputState state = input.DumpState();
				OutputBuffer.BufferState state2 = output.DumpState();
				deflateEncoder.GetBlock(input, output, 8072);
				if (!UseCompressed(deflateEncoder.LastCompressionRatio))
				{
					input.RestoreState(state);
					output.RestoreState(state2);
					copyEncoder.GetBlock(input, output, isFinal: false);
					FlushInputWindows();
				}
				break;
			}
			case DeflaterState.StartingSmallData:
				deflateEncoder.GetBlockHeader(output);
				processingState = DeflaterState.HandlingSmallData;
				goto case DeflaterState.HandlingSmallData;
			case DeflaterState.HandlingSmallData:
				deflateEncoder.GetCompressedData(input, output);
				break;
			}
			return (outputHuffmanTree.BytesWritten, output.BytesWritten);
		}

		public int Finish()
		{
			if (processingState == DeflaterState.CompressThenCheck || processingState == DeflaterState.HandlingSmallData || processingState == DeflaterState.SlowDownForIncompressible1)
			{
				deflateEncoder.GetBlockFooter(output);
				output.FlushBits();
			}
			return output.BytesWritten;
		}

		public bool Finish(byte[] outputBuffer, out int bytesRead)
		{
			if (processingState == DeflaterState.NotStarted)
			{
				bytesRead = 0;
				return true;
			}
			output.UpdateBuffer(outputBuffer);
			if (processingState == DeflaterState.CompressThenCheck || processingState == DeflaterState.HandlingSmallData || processingState == DeflaterState.SlowDownForIncompressible1)
			{
				deflateEncoder.GetBlockFooter(output);
			}
			WriteFinal();
			bytesRead = output.BytesWritten;
			return true;
		}

		void IDisposable.Dispose()
		{
		}

		protected void Dispose(bool disposing)
		{
		}

		private bool UseCompressed(double ratio)
		{
			return ratio <= 1.0;
		}

		private void FlushInputWindows()
		{
			deflateEncoder.FlushInput();
		}

		private void WriteFinal()
		{
			copyEncoder.GetBlock(null, output, isFinal: true);
		}
	}
	internal class FastEncoder
	{
		private FastEncoderWindow inputWindow;

		private Match currentMatch;

		private double lastCompressionRatio;

		internal int BytesInHistory => inputWindow.BytesAvailable;

		internal DeflateInput UnprocessedInput => inputWindow.UnprocessedInput;

		internal double LastCompressionRatio => lastCompressionRatio;

		public FastEncoder()
		{
			inputWindow = new FastEncoderWindow();
			currentMatch = new Match();
		}

		internal void FlushInput()
		{
			inputWindow.FlushWindow();
		}

		internal void GetBlock(DeflateInput input, OutputBuffer output, int maxBytesToCopy)
		{
			WriteDeflatePreamble(output);
			GetCompressedOutput(input, output, maxBytesToCopy);
			WriteEndOfBlock(output);
		}

		internal void GetCompressedData(DeflateInput input, OutputBuffer output)
		{
			GetCompressedOutput(input, output, -1);
		}

		internal void GetBlockHeader(OutputBuffer output)
		{
			WriteDeflatePreamble(output);
		}

		internal void GetBlockFooter(OutputBuffer output)
		{
			WriteEndOfBlock(output);
		}

		private void GetCompressedOutput(DeflateInput input, OutputBuffer output, int maxBytesToCopy)
		{
			int bytesWritten = output.BytesWritten;
			int num = 0;
			int num2 = BytesInHistory + input.Count;
			do
			{
				int num3 = ((input.Count < inputWindow.FreeWindowSpace) ? input.Count : inputWindow.FreeWindowSpace);
				if (maxBytesToCopy >= 1)
				{
					num3 = Math.Min(num3, maxBytesToCopy - num);
				}
				if (num3 > 0)
				{
					inputWindow.CopyBytes(input.Buffer, input.StartIndex, num3);
					input.ConsumeBytes(num3);
					num += num3;
				}
				GetCompressedOutput(output);
			}
			while (SafeToWriteTo(output) && InputAvailable(input) && (maxBytesToCopy < 1 || num < maxBytesToCopy));
			int num4 = output.BytesWritten - bytesWritten;
			int num5 = BytesInHistory + input.Count;
			int num6 = num2 - num5;
			if (num4 != 0)
			{
				lastCompressionRatio = (double)num4 / (double)num6;
			}
		}

		private void GetCompressedOutput(OutputBuffer output)
		{
			while (inputWindow.BytesAvailable > 0 && SafeToWriteTo(output))
			{
				inputWindow.GetNextSymbolOrMatch(currentMatch);
				if (currentMatch.State == MatchState.HasSymbol)
				{
					WriteChar(currentMatch.Symbol, output);
					continue;
				}
				if (currentMatch.State == MatchState.HasMatch)
				{
					WriteMatch(currentMatch.Length, currentMatch.Position, output);
					continue;
				}
				WriteChar(currentMatch.Symbol, output);
				WriteMatch(currentMatch.Length, currentMatch.Position, output);
			}
		}

		private bool InputAvailable(DeflateInput input)
		{
			if (input.Count <= 0)
			{
				return BytesInHistory > 0;
			}
			return true;
		}

		private bool SafeToWriteTo(OutputBuffer output)
		{
			return output.FreeBytes > 16;
		}

		private void WriteEndOfBlock(OutputBuffer output)
		{
			uint num = FastEncoderStatics.FastEncoderLiteralCodeInfo[256];
			int n = (int)(num & 0x1F);
			output.WriteBits(n, num >> 5);
		}

		internal static void WriteMatch(int matchLen, int matchPos, OutputBuffer output)
		{
			uint num = FastEncoderStatics.FastEncoderLiteralCodeInfo[254 + matchLen];
			int num2 = (int)(num & 0x1F);
			if (num2 <= 16)
			{
				output.WriteBits(num2, num >> 5);
			}
			else
			{
				output.WriteBits(16, (num >> 5) & 0xFFFFu);
				output.WriteBits(num2 - 16, num >> 21);
			}
			num = FastEncoderStatics.FastEncoderDistanceCodeInfo[FastEncoderStatics.GetSlot(matchPos)];
			output.WriteBits((int)(num & 0xF), num >> 8);
			int num3 = (int)((num >> 4) & 0xF);
			if (num3 != 0)
			{
				output.WriteBits(num3, (uint)matchPos & FastEncoderStatics.BitMask[num3]);
			}
		}

		internal static void WriteChar(byte b, OutputBuffer output)
		{
			uint num = FastEncoderStatics.FastEncoderLiteralCodeInfo[b];
			output.WriteBits((int)(num & 0x1F), num >> 5);
		}

		internal static void WriteDeflatePreamble(OutputBuffer output)
		{
			output.WriteBytes(FastEncoderStatics.FastEncoderTreeStructureData, 0, FastEncoderStatics.FastEncoderTreeStructureData.Length);
			output.WriteBits(9, 34u);
			output.FlushBits();
			output.ShiftRightWithCarry(3);
		}
	}
	internal static class FastEncoderStatics
	{
		internal static readonly byte[] FastEncoderTreeStructureData;

		internal static readonly byte[] BFinalFastEncoderTreeStructureData;

		internal static readonly uint[] FastEncoderLiteralCodeInfo;

		internal static readonly uint[] FastEncoderDistanceCodeInfo;

		internal static readonly uint[] BitMask;

		internal static readonly byte[] ExtraLengthBits;

		internal static readonly byte[] ExtraDistanceBits;

		internal const int NumChars = 256;

		internal const int NumLengthBaseCodes = 29;

		internal const int NumDistBaseCodes = 30;

		internal const uint FastEncoderPostTreeBitBuf = 34u;

		internal const int FastEncoderPostTreeBitCount = 9;

		internal const uint NoCompressionHeader = 0u;

		internal const int NoCompressionHeaderBitCount = 3;

		internal const uint BFinalNoCompressionHeader = 1u;

		internal const int BFinalNoCompressionHeaderBitCount = 3;

		internal const int MaxCodeLen = 16;

		private static byte[] distLookup;

		static FastEncoderStatics()
		{
			FastEncoderTreeStructureData = new byte[98]
			{
				236, 189, 7, 96, 28, 73, 150, 37, 38, 47,
				109, 202, 123, 127, 74, 245, 74, 215, 224, 116,
				161, 8, 128, 96, 19, 36, 216, 144, 64, 16,
				236, 193, 136, 205, 230, 146, 236, 29, 105, 71,
				35, 41, 171, 42, 129, 202, 101, 86, 101, 93,
				102, 22, 64, 204, 237, 157, 188, 247, 222, 123,
				239, 189, 247, 222, 123, 239, 189, 247, 186, 59,
				157, 78, 39, 247, 223, 255, 63, 92, 102, 100,
				1, 108, 246, 206, 74, 218, 201, 158, 33, 128,
				170, 200, 31, 63, 126, 124, 31, 63
			};
			BFinalFastEncoderTreeStructureData = new byte[98]
			{
				237, 189, 7, 96, 28, 73, 150, 37, 38, 47,
				109, 202, 123, 127, 74, 245, 74, 215, 224, 116,
				161, 8, 128, 96, 19, 36, 216, 144, 64, 16,
				236, 193, 136, 205, 230, 146, 236, 29, 105, 71,
				35, 41, 171, 42, 129, 202, 101, 86, 101, 93,
				102, 22, 64, 204, 237, 157, 188, 247, 222, 123,
				239, 189, 247, 222, 123, 239, 189, 247, 186, 59,
				157, 78, 39, 247, 223, 255, 63, 92, 102, 100,
				1, 108, 246, 206, 74, 218, 201, 158, 33, 128,
				170, 200, 31, 63, 126, 124, 31, 63
			};
			FastEncoderLiteralCodeInfo = new uint[513]
			{
				55278u, 317422u, 186350u, 448494u, 120814u, 382958u, 251886u, 514030u, 14318u, 51180u,
				294u, 276462u, 145390u, 407534u, 79854u, 341998u, 210926u, 473070u, 47086u, 309230u,
				178158u, 440302u, 112622u, 374766u, 243694u, 505838u, 30702u, 292846u, 161774u, 423918u,
				6125u, 96238u, 1318u, 358382u, 9194u, 116716u, 227310u, 489454u, 137197u, 25578u,
				2920u, 3817u, 23531u, 5098u, 1127u, 7016u, 3175u, 12009u, 1896u, 5992u,
				3944u, 7913u, 8040u, 16105u, 21482u, 489u, 232u, 8681u, 4585u, 4328u,
				12777u, 13290u, 2280u, 63470u, 325614u, 6376u, 2537u, 1256u, 10729u, 5352u,
				6633u, 29674u, 56299u, 3304u, 15339u, 194542u, 14825u, 3050u, 1513u, 19434u,
				9705u, 10220u, 5609u, 13801u, 3561u, 11242u, 75756u, 48107u, 456686u, 129006u,
				42988u, 31723u, 391150u, 64491u, 260078u, 522222u, 4078u, 806u, 615u, 2663u,
				1639u, 1830u, 7400u, 744u, 3687u, 166u, 108524u, 11753u, 1190u, 359u,
				2407u, 678u, 1383u, 71661u, 1702u, 422u, 1446u, 3431u, 4840u, 2792u,
				7657u, 6888u, 2027u, 202733u, 26604u, 38893u, 169965u, 266222u, 135150u, 397294u,
				69614u, 331758u, 200686u, 462830u, 36846u, 298990u, 167918u, 430062u, 102382u, 364526u,
				233454u, 495598u, 20462u, 282606u, 151534u, 413678u, 85998u, 348142u, 217070u, 479214u,
				53230u, 315374u, 184302u, 446446u, 118766u, 380910u, 249838u, 511982u, 12270u, 274414u,
				143342u, 405486u, 77806u, 339950u, 208878u, 471022u, 45038u, 307182u, 176110u, 438254u,
				110574u, 372718u, 241646u, 503790u, 28654u, 290798u, 159726u, 421870u, 94190u, 356334u,
				225262u, 487406u, 61422u, 323566u, 192494u, 454638u, 126958u, 389102u, 258030u, 520174u,
				8174u, 270318u, 139246u, 401390u, 73710u, 335854u, 204782u, 466926u, 40942u, 303086u,
				172014u, 434158u, 106478u, 368622u, 237550u, 499694u, 24558u, 286702u, 155630u, 417774u,
				90094u, 352238u, 221166u, 483310u, 57326u, 319470u, 188398u, 450542u, 122862u, 385006u,
				253934u, 516078u, 16366u, 278510u, 147438u, 409582u, 81902u, 344046u, 212974u, 475118u,
				49134u, 311278u, 180206u, 442350u, 114670u, 376814u, 245742u, 507886u, 32750u, 294894u,
				163822u, 425966u, 98286u, 104429u, 235501u, 22509u, 360430u, 153581u, 229358u, 88045u,
				491502u, 219117u, 65518u, 327662u, 196590u, 458734u, 131054u, 132u, 3u, 388u,
				68u, 324u, 197u, 709u, 453u, 966u, 1990u, 38u, 1062u, 935u,
				2983u, 1959u, 4007u, 551u, 1575u, 2599u, 3623u, 104u, 2152u, 4200u,
				6248u, 873u, 4969u, 9065u, 13161u, 1770u, 9962u, 18154u, 26346u, 5867u,
				14059u, 22251u, 30443u, 38635u, 46827u, 55019u, 63211u, 15852u, 32236u, 48620u,
				65004u, 81388u, 97772u, 114156u, 130540u, 27629u, 60397u, 93165u, 125933u, 158701u,
				191469u, 224237u, 257005u, 1004u, 17388u, 33772u, 50156u, 66540u, 82924u, 99308u,
				115692u, 7150u, 39918u, 72686u, 105454u, 138222u, 170990u, 203758u, 236526u, 269294u,
				302062u, 334830u, 367598u, 400366u, 433134u, 465902u, 498670u, 92144u, 223216u, 354288u,
				485360u, 616432u, 747504u, 878576u, 1009648u, 1140720u, 1271792u, 1402864u, 1533936u, 1665008u,
				1796080u, 1927152u, 2058224u, 34799u, 100335u, 165871u, 231407u, 296943u, 362479u, 428015u,
				493551u, 559087u, 624623u, 690159u, 755695u, 821231u, 886767u, 952303u, 1017839u, 59376u,
				190448u, 321520u, 452592u, 583664u, 714736u, 845808u, 976880u, 1107952u, 1239024u, 1370096u,
				1501168u, 1632240u, 1763312u, 1894384u, 2025456u, 393203u, 917491u, 1441779u, 1966067u, 2490355u,
				3014643u, 3538931u, 4063219u, 4587507u, 5111795u, 5636083u, 6160371u, 6684659u, 7208947u, 7733235u,
				8257523u, 8781811u, 9306099u, 9830387u, 10354675u, 10878963u, 11403251u, 11927539u, 12451827u, 12976115u,
				13500403u, 14024691u, 14548979u, 15073267u, 15597555u, 16121843u, 16646131u, 262131u, 786419u, 1310707u,
				1834995u, 2359283u, 2883571u, 3407859u, 3932147u, 4456435u, 4980723u, 5505011u, 6029299u, 6553587u,
				7077875u, 7602163u, 8126451u, 8650739u, 9175027u, 9699315u, 10223603u, 10747891u, 11272179u, 11796467u,
				12320755u, 12845043u, 13369331u, 13893619u, 14417907u, 14942195u, 15466483u, 15990771u, 16515059u, 524275u,
				1048563u, 1572851u, 2097139u, 2621427u, 3145715u, 3670003u, 4194291u, 4718579u, 5242867u, 5767155u,
				6291443u, 6815731u, 7340019u, 7864307u, 8388595u, 8912883u, 9437171u, 9961459u, 10485747u, 11010035u,
				11534323u, 12058611u, 12582899u, 13107187u, 13631475u, 14155763u, 14680051u, 15204339u, 15728627u, 16252915u,
				16777203u, 124913u, 255985u, 387057u, 518129u, 649201u, 780273u, 911345u, 1042417u, 1173489u,
				1304561u, 1435633u, 1566705u, 1697777u, 1828849u, 1959921u, 2090993u, 2222065u, 2353137u, 2484209u,
				2615281u, 2746353u, 2877425u, 3008497u, 3139569u, 3270641u, 3401713u, 3532785u, 3663857u, 3794929u,
				3926001u, 4057073u, 18411u
			};
			FastEncoderDistanceCodeInfo = new uint[32]
			{
				3846u, 130826u, 261899u, 524043u, 65305u, 16152u, 48936u, 32552u, 7991u, 24375u,
				3397u, 12102u, 84u, 7509u, 2148u, 869u, 1140u, 4981u, 3204u, 644u,
				2708u, 1684u, 3748u, 420u, 2484u, 2997u, 1476u, 7109u, 2005u, 6101u,
				0u, 256u
			};
			BitMask = new uint[16]
			{
				0u, 1u, 3u, 7u, 15u, 31u, 63u, 127u, 255u, 511u,
				1023u, 2047u, 4095u, 8191u, 16383u, 32767u
			};
			ExtraLengthBits = new byte[29]
			{
				0, 0, 0, 0, 0, 0, 0, 0, 1, 1,
				1, 1, 2, 2, 2, 2, 3, 3, 3, 3,
				4, 4, 4, 4, 5, 5, 5, 5, 0
			};
			ExtraDistanceBits = new byte[32]
			{
				0, 0, 0, 0, 1, 1, 2, 2, 3, 3,
				4, 4, 5, 5, 6, 6, 7, 7, 8, 8,
				9, 9, 10, 10, 11, 11, 12, 12, 13, 13,
				0, 0
			};
			distLookup = new byte[512];
			int num = 0;
			int i;
			for (i = 0; i < 16; i++)
			{
				for (int j = 0; j < 1 << (int)ExtraDistanceBits[i]; j++)
				{
					distLookup[num++] = (byte)i;
				}
			}
			num >>= 7;
			for (; i < 30; i++)
			{
				for (int k = 0; k < 1 << ExtraDistanceBits[i] - 7; k++)
				{
					distLookup[256 + num++] = (byte)i;
				}
			}
		}

		internal static int GetSlot(int pos)
		{
			return distLookup[(pos < 256) ? pos : (256 + (pos >> 7))];
		}

		public static uint BitReverse(uint code, int length)
		{
			uint num = 0u;
			do
			{
				num |= code & 1u;
				num <<= 1;
				code >>= 1;
			}
			while (--length > 0);
			return num >> 1;
		}
	}
	internal class FastEncoderWindow
	{
		private byte[] window;

		private int bufPos;

		private int bufEnd;

		private const int FastEncoderHashShift = 4;

		private const int FastEncoderHashtableSize = 2048;

		private const int FastEncoderHashMask = 2047;

		private const int FastEncoderWindowSize = 8192;

		private const int FastEncoderWindowMask = 8191;

		private const int FastEncoderMatch3DistThreshold = 16384;

		internal const int MaxMatch = 258;

		internal const int MinMatch = 3;

		private const int SearchDepth = 32;

		private const int GoodLength = 4;

		private const int NiceLength = 32;

		private const int LazyMatchThreshold = 6;

		private ushort[] prev;

		private ushort[] lookup;

		public int BytesAvailable => bufEnd - bufPos;

		public DeflateInput UnprocessedInput => new DeflateInput
		{
			Buffer = window,
			StartIndex = bufPos,
			Count = bufEnd - bufPos
		};

		public int FreeWindowSpace => 16384 - bufEnd;

		public FastEncoderWindow()
		{
			ResetWindow();
		}

		public void FlushWindow()
		{
			ResetWindow();
		}

		private void ResetWindow()
		{
			window = new byte[16646];
			prev = new ushort[8450];
			lookup = new ushort[2048];
			bufPos = 8192;
			bufEnd = bufPos;
		}

		public void CopyBytes(byte[] inputBuffer, int startIndex, int count)
		{
			Array.Copy(inputBuffer, startIndex, window, bufEnd, count);
			bufEnd += count;
		}

		public void MoveWindows()
		{
			Array.Copy(window, bufPos - 8192, window, 0, 8192);
			for (int i = 0; i < 2048; i++)
			{
				int num = lookup[i] - 8192;
				if (num <= 0)
				{
					lookup[i] = 0;
				}
				else
				{
					lookup[i] = (ushort)num;
				}
			}
			for (int i = 0; i < 8192; i++)
			{
				long num2 = (long)prev[i] - 8192L;
				if (num2 <= 0)
				{
					prev[i] = 0;
				}
				else
				{
					prev[i] = (ushort)num2;
				}
			}
			bufPos = 8192;
			bufEnd = bufPos;
		}

		private uint HashValue(uint hash, byte b)
		{
			return (hash << 4) ^ b;
		}

		private uint InsertString(ref uint hash)
		{
			hash = HashValue(hash, window[bufPos + 2]);
			uint num = lookup[hash & 0x7FF];
			lookup[hash & 0x7FF] = (ushort)bufPos;
			prev[bufPos & 0x1FFF] = (ushort)num;
			return num;
		}

		private void InsertStrings(ref uint hash, int matchLen)
		{
			if (bufEnd - bufPos <= matchLen)
			{
				bufPos += matchLen - 1;
				return;
			}
			while (--matchLen > 0)
			{
				InsertString(ref hash);
				bufPos++;
			}
		}

		internal bool GetNextSymbolOrMatch(Match match)
		{
			uint hash = HashValue(0u, window[bufPos]);
			hash = HashValue(hash, window[bufPos + 1]);
			int matchPos = 0;
			int num;
			if (bufEnd - bufPos <= 3)
			{
				num = 0;
			}
			else
			{
				int num2 = (int)InsertString(ref hash);
				if (num2 != 0)
				{
					num = FindMatch(num2, out matchPos, 32, 32);
					if (bufPos + num > bufEnd)
					{
						num = bufEnd - bufPos;
					}
				}
				else
				{
					num = 0;
				}
			}
			if (num < 3)
			{
				match.State = MatchState.HasSymbol;
				match.Symbol = window[bufPos];
				bufPos++;
			}
			else
			{
				bufPos++;
				if (num <= 6)
				{
					int matchPos2 = 0;
					int num3 = (int)InsertString(ref hash);
					int num4;
					if (num3 != 0)
					{
						num4 = FindMatch(num3, out matchPos2, (num < 4) ? 32 : 8, 32);
						if (bufPos + num4 > bufEnd)
						{
							num4 = bufEnd - bufPos;
						}
					}
					else
					{
						num4 = 0;
					}
					if (num4 > num)
					{
						match.State = MatchState.HasSymbolAndMatch;
						match.Symbol = window[bufPos - 1];
						match.Position = matchPos2;
						match.Length = num4;
						bufPos++;
						num = num4;
						InsertStrings(ref hash, num);
					}
					else
					{
						match.State = MatchState.HasMatch;
						match.Position = matchPos;
						match.Length = num;
						num--;
						bufPos++;
						InsertStrings(ref hash, num);
					}
				}
				else
				{
					match.State = MatchState.HasMatch;
					match.Position = matchPos;
					match.Length = num;
					InsertStrings(ref hash, num);
				}
			}
			if (bufPos == 16384)
			{
				MoveWindows();
			}
			return true;
		}

		private int FindMatch(int search, out int matchPos, int searchDepth, int niceLength)
		{
			int num = 0;
			int num2 = 0;
			int num3 = bufPos - 8192;
			byte b = window[bufPos];
			while (search > num3)
			{
				if (window[search + num] == b)
				{
					int i;
					for (i = 0; i < 258 && window[bufPos + i] == window[search + i]; i++)
					{
					}
					if (i > num)
					{
						num = i;
						num2 = search;
						if (i > 32)
						{
							break;
						}
						b = window[bufPos + i];
					}
				}
				if (--searchDepth == 0)
				{
					break;
				}
				search = prev[search & 0x1FFF];
			}
			matchPos = bufPos - num2 - 1;
			if (num == 3 && matchPos >= 16384)
			{
				return 0;
			}
			return num;
		}

		[Conditional("DEBUG")]
		private void VerifyHashes()
		{
			for (int i = 0; i < 2048; i++)
			{
				ushort num = lookup[i];
				while (num != 0 && bufPos - num < 8192)
				{
					ushort num2 = prev[num & 0x1FFF];
					if (bufPos - num2 >= 8192)
					{
						break;
					}
					num = num2;
				}
			}
		}

		private uint RecalculateHash(int position)
		{
			return (uint)((window[position] << 8) ^ (window[position + 1] << 4) ^ window[position + 2]) & 0x7FFu;
		}
	}
	internal interface FileFormats
	{
		byte[] GetHeader();

		void UpdateWithBytesRead(byte[] buffer, int offset, int bytesToCopy);

		byte[] GetFooter();
	}
	internal interface IFileFormatReader
	{
		bool ReadHeader(InputBuffer input);

		bool ReadFooter(InputBuffer input);

		void UpdateWithBytesRead(byte[] buffer, int offset, int bytesToCopy);

		void Validate();
	}
	internal class HuffmanTree
	{
		internal const int MaxLiteralTreeElements = 288;

		internal const int MaxDistTreeElements = 32;

		internal const int EndOfBlockCode = 256;

		internal const int NumberOfCodeLengthTreeElements = 19;

		private int tableBits;

		private short[] table;

		private short[] left;

		private short[] right;

		private byte[] codeLengthArray;

		private int tableMask;

		private static HuffmanTree staticLiteralLengthTree;

		private static HuffmanTree staticDistanceTree;

		public static HuffmanTree StaticLiteralLengthTree => staticLiteralLengthTree;

		public static HuffmanTree StaticDistanceTree => staticDistanceTree;

		static HuffmanTree()
		{
			staticLiteralLengthTree = new HuffmanTree(GetStaticLiteralTreeLength());
			staticDistanceTree = new HuffmanTree(GetStaticDistanceTreeLength());
		}

		public HuffmanTree(byte[] codeLengths)
		{
			codeLengthArray = codeLengths;
			if (codeLengthArray.Length == 288)
			{
				tableBits = 9;
			}
			else
			{
				tableBits = 7;
			}
			tableMask = (1 << tableBits) - 1;
			CreateTable();
		}

		private static byte[] GetStaticLiteralTreeLength()
		{
			byte[] array = new byte[288];
			for (int i = 0; i <= 143; i++)
			{
				array[i] = 8;
			}
			for (int j = 144; j <= 255; j++)
			{
				array[j] = 9;
			}
			for (int k = 256; k <= 279; k++)
			{
				array[k] = 7;
			}
			for (int l = 280; l <= 287; l++)
			{
				array[l] = 8;
			}
			return array;
		}

		private static byte[] GetStaticDistanceTreeLength()
		{
			byte[] array = new byte[32];
			for (int i = 0; i < 32; i++)
			{
				array[i] = 5;
			}
			return array;
		}

		private uint[] CalculateHuffmanCode()
		{
			uint[] array = new uint[17];
			byte[] array2 = codeLengthArray;
			foreach (int num in array2)
			{
				array[num]++;
			}
			array[0] = 0u;
			uint[] array3 = new uint[17];
			uint num2 = 0u;
			for (int j = 1; j <= 16; j++)
			{
				num2 = (array3[j] = num2 + array[j - 1] << 1);
			}
			uint[] array4 = new uint[288];
			for (int k = 0; k < codeLengthArray.Length; k++)
			{
				int num3 = codeLengthArray[k];
				if (num3 > 0)
				{
					array4[k] = FastEncoderStatics.BitReverse(array3[num3], num3);
					array3[num3]++;
				}
			}
			return array4;
		}

		private void CreateTable()
		{
			uint[] array = CalculateHuffmanCode();
			table = new short[1 << tableBits];
			left = new short[2 * codeLengthArray.Length];
			right = new short[2 * codeLengthArray.Length];
			short num = (short)codeLengthArray.Length;
			for (int i = 0; i < codeLengthArray.Length; i++)
			{
				int num2 = codeLengthArray[i];
				if (num2 <= 0)
				{
					continue;
				}
				int num3 = (int)array[i];
				if (num2 <= tableBits)
				{
					int num4 = 1 << num2;
					if (num3 >= num4)
					{
						throw new InvalidOperationException("InvalidHuffmanData");
					}
					int num5 = 1 << tableBits - num2;
					for (int j = 0; j < num5; j++)
					{
						table[num3] = (short)i;
						num3 += num4;
					}
					continue;
				}
				int num6 = num2 - tableBits;
				int num7 = 1 << tableBits;
				int num8 = num3 & ((1 << tableBits) - 1);
				short[] array2 = table;
				do
				{
					short num9 = array2[num8];
					if (num9 == 0)
					{
						array2[num8] = (short)(-num);
						num9 = (short)(-num);
						num = (short)(num + 1);
					}
					if (num9 > 0)
					{
						throw new InvalidOperationException("InvalidHuffmanData");
					}
					array2 = (((num3 & num7) != 0) ? right : left);
					num8 = -num9;
					num7 <<= 1;
					num6--;
				}
				while (num6 != 0);
				array2[num8] = (short)i;
			}
		}

		public (int symbol, int len) GetNextSymbol(InputBuffer input)
		{
			uint num = input.TryLoad16Bits();
			if (input.AvailableBits == 0)
			{
				return (-1, 0);
			}
			int num2 = table[num & tableMask];
			if (num2 < 0)
			{
				uint num3 = (uint)(1 << tableBits);
				do
				{
					num2 = -num2;
					num2 = (((num & num3) != 0) ? right[num2] : left[num2]);
					num3 <<= 1;
				}
				while (num2 < 0);
			}
			int num4 = codeLengthArray[num2];
			if (num4 <= 0)
			{
				throw new InvalidOperationException("InvalidHuffmanData");
			}
			if (num4 > input.AvailableBits)
			{
				return (-1, num4);
			}
			input.SkipBits(num4);
			return (num2, num4);
		}
	}
	public interface IInflater : IDisposable
	{
		bool NeedsInput();

		void SetInput(byte[] inputBytes, byte[] inputTreeBytes);

		int Inflate(byte[] bytes, int offset, int length);

		bool Finished();
	}
	public interface IDeflater : IDisposable
	{
		bool NeedsInput();

		void SetInput(byte[] inputBuffer);

		(int huffman, int data) GetDeflateOutput(byte[] huffmanBuffer, byte[] outputBuffer);

		bool Finish(byte[] outputBuffer, out int bytesRead);
	}
	internal class MultiPartInflater : IInflater, IDisposable
	{
		private static readonly byte[] extraLengthBits = new byte[29]
		{
			0, 0, 0, 0, 0, 0, 0, 0, 1, 1,
			1, 1, 2, 2, 2, 2, 3, 3, 3, 3,
			4, 4, 4, 4, 5, 5, 5, 5, 0
		};

		private static readonly int[] lengthBase = new int[29]
		{
			3, 4, 5, 6, 7, 8, 9, 10, 11, 13,
			15, 17, 19, 23, 27, 31, 35, 43, 51, 59,
			67, 83, 99, 115, 131, 163, 195, 227, 258
		};

		private static readonly int[] distanceBasePosition = new int[32]
		{
			1, 2, 3, 4, 5, 7, 9, 13, 17, 25,
			33, 49, 65, 97, 129, 193, 257, 385, 513, 769,
			1025, 1537, 2049, 3073, 4097, 6145, 8193, 12289, 16385, 24577,
			0, 0
		};

		private static readonly byte[] codeOrder = new byte[19]
		{
			16, 17, 18, 0, 8, 7, 9, 6, 10, 5,
			11, 4, 12, 3, 13, 2, 14, 1, 15
		};

		private static readonly byte[] staticDistanceTreeTable = new byte[32]
		{
			0, 16, 8, 24, 4, 20, 12, 28, 2, 18,
			10, 26, 6, 22, 14, 30, 1, 17, 9, 25,
			5, 21, 13, 29, 3, 19, 11, 27, 7, 23,
			15, 31
		};

		private OutputWindow output;

		private InputBuffer input;

		private InputBuffer inputTree;

		private HuffmanTree literalLengthTree;

		private HuffmanTree distanceTree;

		private InflaterState state;

		private bool hasFormatReader;

		private int bfinal;

		private BlockType blockType;

		private byte[] blockLengthBuffer = new byte[4];

		private int blockLength;

		private int length;

		private int distanceCode;

		private int extraBits;

		private int loopCounter;

		private int literalLengthCodeCount;

		private int distanceCodeCount;

		private int codeLengthCodeCount;

		private int codeArraySize;

		private int lengthCode;

		private byte[] codeList;

		private byte[] codeLengthTreeCodeLength;

		private HuffmanTree codeLengthTree;

		private IFileFormatReader formatReader;

		public int AvailableOutput => output.AvailableBytes;

		public MultiPartInflater()
			: this(null)
		{
		}

		internal MultiPartInflater(IFileFormatReader reader)
		{
			output = new OutputWindow();
			input = new InputBuffer();
			inputTree = new InputBuffer();
			codeList = new byte[320];
			codeLengthTreeCodeLength = new byte[19];
			if (reader != null)
			{
				formatReader = reader;
				hasFormatReader = true;
			}
			Reset();
		}

		internal void SetFileFormatReader(IFileFormatReader reader)
		{
			formatReader = reader;
			hasFormatReader = true;
			Reset();
		}

		private void Reset()
		{
			if (hasFormatReader)
			{
				state = InflaterState.ReadingHeader;
			}
			else
			{
				state = InflaterState.ReadingBFinal;
			}
		}

		public void SetInput(byte[] inputBytes, byte[] inputTreeBytes)
		{
			input.SetInput(inputBytes, 0, inputBytes.Length);
			inputTree.SetInput(inputTreeBytes, 0, inputTreeBytes.Length);
		}

		public bool Finished()
		{
			if (state != InflaterState.Done)
			{
				return state == InflaterState.VerifyingFooter;
			}
			return true;
		}

		public bool NeedsInput()
		{
			return input.NeedsInput();
		}

		public int Inflate(byte[] bytes, int offset, int length)
		{
			int num = 0;
			do
			{
				int num2 = output.CopyTo(bytes, offset, length);
				if (num2 > 0)
				{
					if (hasFormatReader)
					{
						formatReader.UpdateWithBytesRead(bytes, offset, num2);
					}
					offset += num2;
					num += num2;
					length -= num2;
					break;
				}
			}
			while (length != 0 && !Finished() && Decode());
			if (state == InflaterState.VerifyingFooter && output.AvailableBytes == 0)
			{
				formatReader.Validate();
			}
			return num;
		}

		private bool Decode()
		{
			bool end_of_block_code_seen = false;
			bool flag = false;
			if (Finished())
			{
				return true;
			}
			if (hasFormatReader)
			{
				if (state == InflaterState.ReadingHeader)
				{
					if (!formatReader.ReadHeader(input))
					{
						return false;
					}
					state = InflaterState.ReadingBFinal;
				}
				else if (state == InflaterState.StartReadingFooter || state == InflaterState.ReadingFooter)
				{
					if (!formatReader.ReadFooter(input))
					{
						return false;
					}
					state = InflaterState.VerifyingFooter;
					return true;
				}
			}
			if (state == InflaterState.ReadingBFinal)
			{
				if (!input.EnsureBitsAvailable(1))
				{
					return false;
				}
				bfinal = input.GetBits(1);
				state = InflaterState.ReadingBType;
			}
			if (state == InflaterState.ReadingBType)
			{
				if (!input.EnsureBitsAvailable(2))
				{
					state = InflaterState.ReadingBType;
					return false;
				}
				blockType = (BlockType)input.GetBits(2);
				if (blockType == BlockType.Dynamic)
				{
					state = InflaterState.ReadingNumLitCodes;
				}
				else if (blockType == BlockType.Static)
				{
					literalLengthTree = HuffmanTree.StaticLiteralLengthTree;
					distanceTree = HuffmanTree.StaticDistanceTree;
					state = InflaterState.DecodeTop;
				}
				else
				{
					if (blockType != 0)
					{
						throw new InvalidOperationException("UnknownBlockType");
					}
					state = InflaterState.UncompressedAligning;
				}
			}
			if (blockType == BlockType.Dynamic)
			{
				flag = ((state >= InflaterState.DecodeTop) ? DecodeBlock(out end_of_block_code_seen) : DecodeDynamicBlockHeader());
			}
			else if (blockType == BlockType.Static)
			{
				flag = DecodeBlock(out end_of_block_code_seen);
			}
			else
			{
				if (blockType != 0)
				{
					throw new InvalidOperationException("UnknownBlockType");
				}
				flag = DecodeUncompressedBlock(out end_of_block_code_seen);
			}
			if (end_of_block_code_seen && bfinal != 0)
			{
				if (hasFormatReader)
				{
					state = InflaterState.StartReadingFooter;
				}
				else
				{
					state = InflaterState.Done;
				}
			}
			return flag;
		}

		private bool DecodeUncompressedBlock(out bool end_of_block)
		{
			end_of_block = false;
			while (true)
			{
				switch (state)
				{
				case InflaterState.UncompressedAligning:
					input.SkipToByteBoundary();
					state = InflaterState.UncompressedByte1;
					goto case InflaterState.UncompressedByte1;
				case InflaterState.UncompressedByte1:
				case InflaterState.UncompressedByte2:
				case InflaterState.UncompressedByte3:
				case InflaterState.UncompressedByte4:
				{
					int bits = input.GetBits(8);
					if (bits < 0)
					{
						return false;
					}
					blockLengthBuffer[(int)(state - 16)] = (byte)bits;
					if (state == InflaterState.UncompressedByte4)
					{
						blockLength = blockLengthBuffer[0] + blockLengthBuffer[1] * 256;
						int num2 = blockLengthBuffer[2] + blockLengthBuffer[3] * 256;
						if ((ushort)blockLength != (ushort)(~num2))
						{
							throw new InvalidOperationException("InvalidBlockLength");
						}
					}
					break;
				}
				case InflaterState.DecodingUncompressed:
				{
					int num = output.CopyFrom(input, blockLength);
					blockLength -= num;
					if (blockLength == 0)
					{
						state = InflaterState.ReadingBFinal;
						end_of_block = true;
						return true;
					}
					if (output.FreeBytes == 0)
					{
						return true;
					}
					return false;
				}
				default:
					throw new InvalidOperationException("UnknownState");
				}
				state++;
			}
		}

		private bool DecodeBlock(out bool end_of_block_code_seen)
		{
			end_of_block_code_seen = false;
			int num = output.FreeBytes;
			while (num > 258)
			{
				switch (state)
				{
				case InflaterState.DecodeTop:
				{
					int item = literalLengthTree.GetNextSymbol(input).symbol;
					if (item < 0)
					{
						return false;
					}
					if (item < 256)
					{
						output.Write((byte)item);
						num--;
						break;
					}
					if (item == 256)
					{
						end_of_block_code_seen = true;
						state = InflaterState.ReadingBFinal;
						return true;
					}
					item -= 257;
					if (item < 8)
					{
						item += 3;
						extraBits = 0;
					}
					else if (item == 28)
					{
						item = 258;
						extraBits = 0;
					}
					else
					{
						if (item < 0 || item >= extraLengthBits.Length)
						{
							throw new InvalidOperationException("GenericInvalidData");
						}
						extraBits = extraLengthBits[item];
					}
					length = item;
					goto case InflaterState.HaveInitialLength;
				}
				case InflaterState.HaveInitialLength:
					if (extraBits > 0)
					{
						state = InflaterState.HaveInitialLength;
						int bits2 = input.GetBits(extraBits);
						if (bits2 < 0)
						{
							return false;
						}
						if (length < 0 || length >= lengthBase.Length)
						{
							throw new InvalidOperationException("GenericInvalidData");
						}
						length = lengthBase[length] + bits2;
					}
					state = InflaterState.HaveFullLength;
					goto case InflaterState.HaveFullLength;
				case InflaterState.HaveFullLength:
					if (blockType == BlockType.Dynamic)
					{
						distanceCode = distanceTree.GetNextSymbol(input).symbol;
					}
					else
					{
						distanceCode = input.GetBits(5);
						if (distanceCode >= 0)
						{
							distanceCode = staticDistanceTreeTable[distanceCode];
						}
					}
					if (distanceCode < 0)
					{
						return false;
					}
					state = InflaterState.HaveDistCode;
					goto case InflaterState.HaveDistCode;
				case InflaterState.HaveDistCode:
				{
					int distance;
					if (distanceCode > 3)
					{
						extraBits = distanceCode - 2 >> 1;
						int bits = input.GetBits(extraBits);
						if (bits < 0)
						{
							return false;
						}
						distance = distanceBasePosition[distanceCode] + bits;
					}
					else
					{
						distance = distanceCode + 1;
					}
					output.WriteLengthDistance(length, distance);
					num -= length;
					state = InflaterState.DecodeTop;
					break;
				}
				default:
					throw new InvalidOperationException("UnknownState");
				}
			}
			return true;
		}

		private bool DecodeDynamicBlockHeader()
		{
			int num = 0;
			switch (state)
			{
			case InflaterState.ReadingNumLitCodes:
				literalLengthCodeCount = inputTree.GetBits(5);
				num += 5;
				if (literalLengthCodeCount < 0)
				{
					return false;
				}
				literalLengthCodeCount += 257;
				state = InflaterState.ReadingNumDistCodes;
				goto case InflaterState.ReadingNumDistCodes;
			case InflaterState.ReadingNumDistCodes:
				distanceCodeCount = inputTree.GetBits(5);
				num += 5;
				if (distanceCodeCount < 0)
				{
					return false;
				}
				distanceCodeCount++;
				state = InflaterState.ReadingNumCodeLengthCodes;
				goto case InflaterState.ReadingNumCodeLengthCodes;
			case InflaterState.ReadingNumCodeLengthCodes:
				codeLengthCodeCount = inputTree.GetBits(4);
				num += 4;
				if (codeLengthCodeCount < 0)
				{
					return false;
				}
				codeLengthCodeCount += 4;
				loopCounter = 0;
				state = InflaterState.ReadingCodeLengthCodes;
				goto case InflaterState.ReadingCodeLengthCodes;
			case InflaterState.ReadingCodeLengthCodes:
			{
				while (loopCounter < codeLengthCodeCount)
				{
					int bits = inputTree.GetBits(3);
					num += 3;
					if (bits < 0)
					{
						return false;
					}
					codeLengthTreeCodeLength[codeOrder[loopCounter]] = (byte)bits;
					loopCounter++;
				}
				for (int l = codeLengthCodeCount; l < codeOrder.Length; l++)
				{
					codeLengthTreeCodeLength[codeOrder[l]] = 0;
				}
				codeLengthTree = new HuffmanTree(codeLengthTreeCodeLength);
				codeArraySize = literalLengthCodeCount + distanceCodeCount;
				loopCounter = 0;
				state = InflaterState.ReadingTreeCodesBefore;
				goto case InflaterState.ReadingTreeCodesBefore;
			}
			case InflaterState.ReadingTreeCodesBefore:
			case InflaterState.ReadingTreeCodesAfter:
			{
				while (loopCounter < codeArraySize)
				{
					if (state == InflaterState.ReadingTreeCodesBefore)
					{
						(int, int) nextSymbol = codeLengthTree.GetNextSymbol(inputTree);
						lengthCode = nextSymbol.Item1;
						num += nextSymbol.Item2;
						if (lengthCode < 0)
						{
							return false;
						}
					}
					if (lengthCode <= 15)
					{
						codeList[loopCounter++] = (byte)lengthCode;
					}
					else
					{
						if (!inputTree.EnsureBitsAvailable(7))
						{
							state = InflaterState.ReadingTreeCodesAfter;
							return false;
						}
						if (lengthCode == 16)
						{
							if (loopCounter == 0)
							{
								throw new InvalidOperationException("Reading Huffman tree codes: can't have \"prev code\" on first code");
							}
							byte b = codeList[loopCounter - 1];
							int num2 = inputTree.GetBits(2) + 3;
							num += 2;
							if (loopCounter + num2 > codeArraySize)
							{
								throw new InvalidOperationException("Reading Huffman tree codes [16]: loopCounter + repeatCount > codeArraySize");
							}
							for (int i = 0; i < num2; i++)
							{
								codeList[loopCounter++] = b;
							}
						}
						else if (lengthCode == 17)
						{
							int num2 = inputTree.GetBits(3) + 3;
							num += 3;
							if (loopCounter + num2 > codeArraySize)
							{
								throw new InvalidOperationException("Reading Huffman tree codes [17]: loopCounter + repeatCount > codeArraySize");
							}
							for (int j = 0; j < num2; j++)
							{
								codeList[loopCounter++] = 0;
							}
						}
						else
						{
							int num2 = inputTree.GetBits(7) + 11;
							num += 7;
							if (loopCounter + num2 > codeArraySize)
							{
								throw new InvalidOperationException("Reading Huffman tree codes [18]: loopCounter + repeatCount > codeArraySize");
							}
							for (int k = 0; k < num2; k++)
							{
								codeList[loopCounter++] = 0;
							}
						}
					}
					state = InflaterState.ReadingTreeCodesBefore;
				}
				byte[] array = new byte[288];
				byte[] array2 = new byte[32];
				Array.Copy(codeList, array, literalLengthCodeCount);
				Array.Copy(codeList, literalLengthCodeCount, array2, 0, distanceCodeCount);
				if (array[256] == 0)
				{
					throw new InvalidOperationException("Reading Huffman tree codes: EndOfBlockCode code missing");
				}
				literalLengthTree = new HuffmanTree(array);
				distanceTree = new HuffmanTree(array2);
				state = InflaterState.DecodeTop;
				return true;
			}
			default:
				throw new InvalidOperationException("Reading Huffman tree codes: UnknownState");
			}
		}

		public void Dispose()
		{
		}
	}
	internal enum InflaterState
	{
		ReadingHeader = 0,
		ReadingBFinal = 2,
		ReadingBType = 3,
		ReadingNumLitCodes = 4,
		ReadingNumDistCodes = 5,
		ReadingNumCodeLengthCodes = 6,
		ReadingCodeLengthCodes = 7,
		ReadingTreeCodesBefore = 8,
		ReadingTreeCodesAfter = 9,
		DecodeTop = 10,
		HaveInitialLength = 11,
		HaveFullLength = 12,
		HaveDistCode = 13,
		UncompressedAligning = 15,
		UncompressedByte1 = 16,
		UncompressedByte2 = 17,
		UncompressedByte3 = 18,
		UncompressedByte4 = 19,
		DecodingUncompressed = 20,
		StartReadingFooter = 21,
		ReadingFooter = 22,
		VerifyingFooter = 23,
		Done = 24
	}
	internal class Inflater : IInflater, IDisposable
	{
		private static readonly byte[] extraLengthBits = new byte[29]
		{
			0, 0, 0, 0, 0, 0, 0, 0, 1, 1,
			1, 1, 2, 2, 2, 2, 3, 3, 3, 3,
			4, 4, 4, 4, 5, 5, 5, 5, 0
		};

		private static readonly int[] lengthBase = new int[29]
		{
			3, 4, 5, 6, 7, 8, 9, 10, 11, 13,
			15, 17, 19, 23, 27, 31, 35, 43, 51, 59,
			67, 83, 99, 115, 131, 163, 195, 227, 258
		};

		private static readonly int[] distanceBasePosition = new int[32]
		{
			1, 2, 3, 4, 5, 7, 9, 13, 17, 25,
			33, 49, 65, 97, 129, 193, 257, 385, 513, 769,
			1025, 1537, 2049, 3073, 4097, 6145, 8193, 12289, 16385, 24577,
			0, 0
		};

		private static readonly byte[] codeOrder = new byte[19]
		{
			16, 17, 18, 0, 8, 7, 9, 6, 10, 5,
			11, 4, 12, 3, 13, 2, 14, 1, 15
		};

		private static readonly byte[] staticDistanceTreeTable = new byte[32]
		{
			0, 16, 8, 24, 4, 20, 12, 28, 2, 18,
			10, 26, 6, 22, 14, 30, 1, 17, 9, 25,
			5, 21, 13, 29, 3, 19, 11, 27, 7, 23,
			15, 31
		};

		private OutputWindow output;

		private InputBuffer input;

		private HuffmanTree literalLengthTree;

		private HuffmanTree distanceTree;

		private InflaterState state;

		private bool hasFormatReader;

		private int bfinal;

		private BlockType blockType;

		private byte[] blockLengthBuffer = new byte[4];

		private int blockLength;

		private int length;

		private int distanceCode;

		private int extraBits;

		private int loopCounter;

		private int literalLengthCodeCount;

		private int distanceCodeCount;

		private int codeLengthCodeCount;

		private int codeArraySize;

		private int lengthCode;

		private byte[] codeList;

		private byte[] codeLengthTreeCodeLength;

		private HuffmanTree codeLengthTree;

		private IFileFormatReader formatReader;

		public int AvailableOutput => output.AvailableBytes;

		public Inflater()
			: this(null)
		{
		}

		internal Inflater(IFileFormatReader reader)
		{
			output = new OutputWindow();
			input = new InputBuffer();
			codeList = new byte[320];
			codeLengthTreeCodeLength = new byte[19];
			if (reader != null)
			{
				formatReader = reader;
				hasFormatReader = true;
			}
			Reset();
		}

		internal void SetFileFormatReader(IFileFormatReader reader)
		{
			formatReader = reader;
			hasFormatReader = true;
			Reset();
		}

		private void Reset()
		{
			if (hasFormatReader)
			{
				state = InflaterState.ReadingHeader;
			}
			else
			{
				state = InflaterState.ReadingBFinal;
			}
		}

		public void SetInput(byte[] inputBytes, byte[] inputTreeBytes)
		{
			input.SetInput(inputBytes, 0, inputBytes.Length);
		}

		public bool Finished()
		{
			if (state != InflaterState.Done)
			{
				return state == InflaterState.VerifyingFooter;
			}
			return true;
		}

		public bool NeedsInput()
		{
			return input.NeedsInput();
		}

		public int Inflate(byte[] bytes, int offset, int length)
		{
			int num = 0;
			do
			{
				int num2 = output.CopyTo(bytes, offset, length);
				if (num2 > 0)
				{
					if (hasFormatReader)
					{
						formatReader.UpdateWithBytesRead(bytes, offset, num2);
					}
					offset += num2;
					num += num2;
					length -= num2;
					break;
				}
			}
			while (length != 0 && !Finished() && Decode());
			if (state == InflaterState.VerifyingFooter && output.AvailableBytes == 0)
			{
				formatReader.Validate();
			}
			return num;
		}

		private bool Decode()
		{
			bool end_of_block_code_seen = false;
			bool flag = false;
			if (Finished())
			{
				return true;
			}
			if (hasFormatReader)
			{
				if (state == InflaterState.ReadingHeader)
				{
					if (!formatReader.ReadHeader(input))
					{
						return false;
					}
					state = InflaterState.ReadingBFinal;
				}
				else if (state == InflaterState.StartReadingFooter || state == InflaterState.ReadingFooter)
				{
					if (!formatReader.ReadFooter(input))
					{
						return false;
					}
					state = InflaterState.VerifyingFooter;
					return true;
				}
			}
			if (state == InflaterState.ReadingBFinal)
			{
				if (!input.EnsureBitsAvailable(1))
				{
					return false;
				}
				bfinal = input.GetBits(1);
				state = InflaterState.ReadingBType;
			}
			if (state == InflaterState.ReadingBType)
			{
				if (!input.EnsureBitsAvailable(2))
				{
					state = InflaterState.ReadingBType;
					return false;
				}
				blockType = (BlockType)input.GetBits(2);
				if (blockType == BlockType.Dynamic)
				{
					state = InflaterState.ReadingNumLitCodes;
				}
				else if (blockType == BlockType.Static)
				{
					literalLengthTree = HuffmanTree.StaticLiteralLengthTree;
					distanceTree = HuffmanTree.StaticDistanceTree;
					state = InflaterState.DecodeTop;
				}
				else
				{
					if (blockType != 0)
					{
						throw new InvalidOperationException("UnknownBlockType");
					}
					state = InflaterState.UncompressedAligning;
				}
			}
			if (blockType == BlockType.Dynamic)
			{
				flag = ((state >= InflaterState.DecodeTop) ? DecodeBlock(out end_of_block_code_seen) : DecodeDynamicBlockHeader());
			}
			else if (blockType == BlockType.Static)
			{
				flag = DecodeBlock(out end_of_block_code_seen);
			}
			else
			{
				if (blockType != 0)
				{
					throw new InvalidOperationException("UnknownBlockType");
				}
				flag = DecodeUncompressedBlock(out end_of_block_code_seen);
			}
			if (end_of_block_code_seen && bfinal != 0)
			{
				if (hasFormatReader)
				{
					state = InflaterState.StartReadingFooter;
				}
				else
				{
					state = InflaterState.Done;
				}
			}
			return flag;
		}

		private bool DecodeUncompressedBlock(out bool end_of_block)
		{
			end_of_block = false;
			while (true)
			{
				switch (state)
				{
				case InflaterState.UncompressedAligning:
					input.SkipToByteBoundary();
					state = InflaterState.UncompressedByte1;
					goto case InflaterState.UncompressedByte1;
				case InflaterState.UncompressedByte1:
				case InflaterState.UncompressedByte2:
				case InflaterState.UncompressedByte3:
				case InflaterState.UncompressedByte4:
				{
					int bits = input.GetBits(8);
					if (bits < 0)
					{
						return false;
					}
					blockLengthBuffer[(int)(state - 16)] = (byte)bits;
					if (state == InflaterState.UncompressedByte4)
					{
						blockLength = blockLengthBuffer[0] + blockLengthBuffer[1] * 256;
						int num2 = blockLengthBuffer[2] + blockLengthBuffer[3] * 256;
						if ((ushort)blockLength != (ushort)(~num2))
						{
							throw new InvalidOperationException("InvalidBlockLength");
						}
					}
					break;
				}
				case InflaterState.DecodingUncompressed:
				{
					int num = output.CopyFrom(input, blockLength);
					blockLength -= num;
					if (blockLength == 0)
					{
						state = InflaterState.ReadingBFinal;
						end_of_block = true;
						return true;
					}
					if (output.FreeBytes == 0)
					{
						return true;
					}
					return false;
				}
				default:
					throw new InvalidOperationException("UnknownState");
				}
				state++;
			}
		}

		private bool DecodeBlock(out bool end_of_block_code_seen)
		{
			end_of_block_code_seen = false;
			int num = output.FreeBytes;
			while (num > 258)
			{
				switch (state)
				{
				case InflaterState.DecodeTop:
				{
					int item = literalLengthTree.GetNextSymbol(input).symbol;
					if (item < 0)
					{
						return false;
					}
					if (item < 256)
					{
						output.Write((byte)item);
						num--;
						break;
					}
					if (item == 256)
					{
						end_of_block_code_seen = true;
						state = InflaterState.ReadingBFinal;
						return true;
					}
					item -= 257;
					if (item < 8)
					{
						item += 3;
						extraBits = 0;
					}
					else if (item == 28)
					{
						item = 258;
						extraBits = 0;
					}
					else
					{
						if (item < 0 || item >= extraLengthBits.Length)
						{
							throw new InvalidOperationException("GenericInvalidData");
						}
						extraBits = extraLengthBits[item];
					}
					length = item;
					goto case InflaterState.HaveInitialLength;
				}
				case InflaterState.HaveInitialLength:
					if (extraBits > 0)
					{
						state = InflaterState.HaveInitialLength;
						int bits2 = input.GetBits(extraBits);
						if (bits2 < 0)
						{
							return false;
						}
						if (length < 0 || length >= lengthBase.Length)
						{
							throw new InvalidOperationException("GenericInvalidData");
						}
						length = lengthBase[length] + bits2;
					}
					state = InflaterState.HaveFullLength;
					goto case InflaterState.HaveFullLength;
				case InflaterState.HaveFullLength:
					if (blockType == BlockType.Dynamic)
					{
						distanceCode = distanceTree.GetNextSymbol(input).symbol;
					}
					else
					{
						distanceCode = input.GetBits(5);
						if (distanceCode >= 0)
						{
							distanceCode = staticDistanceTreeTable[distanceCode];
						}
					}
					if (distanceCode < 0)
					{
						return false;
					}
					state = InflaterState.HaveDistCode;
					goto case InflaterState.HaveDistCode;
				case InflaterState.HaveDistCode:
				{
					int distance;
					if (distanceCode > 3)
					{
						extraBits = distanceCode - 2 >> 1;
						int bits = input.GetBits(extraBits);
						if (bits < 0)
						{
							return false;
						}
						distance = distanceBasePosition[distanceCode] + bits;
					}
					else
					{
						distance = distanceCode + 1;
					}
					output.WriteLengthDistance(length, distance);
					num -= length;
					state = InflaterState.DecodeTop;
					break;
				}
				default:
					throw new InvalidOperationException("UnknownState");
				}
			}
			return true;
		}

		private bool DecodeDynamicBlockHeader()
		{
			int num = 0;
			switch (state)
			{
			case InflaterState.ReadingNumLitCodes:
				literalLengthCodeCount = input.GetBits(5);
				num += 5;
				if (literalLengthCodeCount < 0)
				{
					return false;
				}
				literalLengthCodeCount += 257;
				state = InflaterState.ReadingNumDistCodes;
				goto case InflaterState.ReadingNumDistCodes;
			case InflaterState.ReadingNumDistCodes:
				distanceCodeCount = input.GetBits(5);
				num += 5;
				if (distanceCodeCount < 0)
				{
					return false;
				}
				distanceCodeCount++;
				state = InflaterState.ReadingNumCodeLengthCodes;
				goto case InflaterState.ReadingNumCodeLengthCodes;
			case InflaterState.ReadingNumCodeLengthCodes:
				codeLengthCodeCount = input.GetBits(4);
				num += 4;
				if (codeLengthCodeCount < 0)
				{
					return false;
				}
				codeLengthCodeCount += 4;
				loopCounter = 0;
				state = InflaterState.ReadingCodeLengthCodes;
				goto case InflaterState.ReadingCodeLengthCodes;
			case InflaterState.ReadingCodeLengthCodes:
			{
				while (loopCounter < codeLengthCodeCount)
				{
					int bits = input.GetBits(3);
					num += 3;
					if (bits < 0)
					{
						return false;
					}
					codeLengthTreeCodeLength[codeOrder[loopCounter]] = (byte)bits;
					loopCounter++;
				}
				for (int l = codeLengthCodeCount; l < codeOrder.Length; l++)
				{
					codeLengthTreeCodeLength[codeOrder[l]] = 0;
				}
				codeLengthTree = new HuffmanTree(codeLengthTreeCodeLength);
				codeArraySize = literalLengthCodeCount + distanceCodeCount;
				loopCounter = 0;
				state = InflaterState.ReadingTreeCodesBefore;
				goto case InflaterState.ReadingTreeCodesBefore;
			}
			case InflaterState.ReadingTreeCodesBefore:
			case InflaterState.ReadingTreeCodesAfter:
			{
				while (loopCounter < codeArraySize)
				{
					if (state == InflaterState.ReadingTreeCodesBefore)
					{
						(int, int) nextSymbol = codeLengthTree.GetNextSymbol(input);
						lengthCode = nextSymbol.Item1;
						num += nextSymbol.Item2;
						if (lengthCode < 0)
						{
							return false;
						}
					}
					if (lengthCode <= 15)
					{
						codeList[loopCounter++] = (byte)lengthCode;
					}
					else
					{
						if (!input.EnsureBitsAvailable(7))
						{
							state = InflaterState.ReadingTreeCodesAfter;
							return false;
						}
						if (lengthCode == 16)
						{
							if (loopCounter == 0)
							{
								throw new InvalidOperationException("Reading Huffman tree codes: can't have \"prev code\" on first code");
							}
							byte b = codeList[loopCounter - 1];
							int num2 = input.GetBits(2) + 3;
							num += 2;
							if (loopCounter + num2 > codeArraySize)
							{
								throw new InvalidOperationException("Reading Huffman tree codes [16]: loopCounter + repeatCount > codeArraySize");
							}
							for (int i = 0; i < num2; i++)
							{
								codeList[loopCounter++] = b;
							}
						}
						else if (lengthCode == 17)
						{
							int num2 = input.GetBits(3) + 3;
							num += 3;
							if (loopCounter + num2 > codeArraySize)
							{
								throw new InvalidOperationException("Reading Huffman tree codes [17]: loopCounter + repeatCount > codeArraySize");
							}
							for (int j = 0; j < num2; j++)
							{
								codeList[loopCounter++] = 0;
							}
						}
						else
						{
							int num2 = input.GetBits(7) + 11;
							num += 7;
							if (loopCounter + num2 > codeArraySize)
							{
								throw new InvalidOperationException("Reading Huffman tree codes [18]: loopCounter + repeatCount > codeArraySize");
							}
							for (int k = 0; k < num2; k++)
							{
								codeList[loopCounter++] = 0;
							}
						}
					}
					state = InflaterState.ReadingTreeCodesBefore;
				}
				byte[] array = new byte[288];
				byte[] array2 = new byte[32];
				Array.Copy(codeList, array, literalLengthCodeCount);
				Array.Copy(codeList, literalLengthCodeCount, array2, 0, distanceCodeCount);
				if (array[256] == 0)
				{
					throw new InvalidOperationException("Reading Huffman tree codes: EndOfBlockCode code missing");
				}
				literalLengthTree = new HuffmanTree(array);
				distanceTree = new HuffmanTree(array2);
				state = InflaterState.DecodeTop;
				return true;
			}
			default:
				throw new InvalidOperationException("Reading Huffman tree codes: UnknownState");
			}
		}

		public void Dispose()
		{
		}
	}
	internal class InputBuffer
	{
		private byte[] buffer;

		private int start;

		private int end;

		private uint bitBuffer;

		private int bitsInBuffer;

		public int AvailableBits => bitsInBuffer;

		public int AvailableBytes => end - start + bitsInBuffer / 8;

		public bool EnsureBitsAvailable(int count)
		{
			if (bitsInBuffer < count)
			{
				if (NeedsInput())
				{
					return false;
				}
				bitBuffer |= (uint)(buffer[start++] << bitsInBuffer);
				bitsInBuffer += 8;
				if (bitsInBuffer < count)
				{
					if (NeedsInput())
					{
						return false;
					}
					bitBuffer |= (uint)(buffer[start++] << bitsInBuffer);
					bitsInBuffer += 8;
				}
			}
			return true;
		}

		public uint TryLoad16Bits()
		{
			if (bitsInBuffer < 8)
			{
				if (start < end)
				{
					bitBuffer |= (uint)(buffer[start++] << bitsInBuffer);
					bitsInBuffer += 8;
				}
				if (start < end)
				{
					bitBuffer |= (uint)(buffer[start++] << bitsInBuffer);
					bitsInBuffer += 8;
				}
			}
			else if (bitsInBuffer < 16 && start < end)
			{
				bitBuffer |= (uint)(buffer[start++] << bitsInBuffer);
				bitsInBuffer += 8;
			}
			return bitBuffer;
		}

		private uint GetBitMask(int count)
		{
			return (uint)((1 << count) - 1);
		}

		public int GetBits(int count)
		{
			if (!EnsureBitsAvailable(count))
			{
				return -1;
			}
			uint result = bitBuffer & GetBitMask(count);
			bitBuffer >>= count;
			bitsInBuffer -= count;
			return (int)result;
		}

		public int CopyTo(byte[] output, int offset, int length)
		{
			int num = 0;
			while (bitsInBuffer > 0 && length > 0)
			{
				output[offset++] = (byte)bitBuffer;
				bitBuffer >>= 8;
				bitsInBuffer -= 8;
				length--;
				num++;
			}
			if (length == 0)
			{
				return num;
			}
			int num2 = end - start;
			if (length > num2)
			{
				length = num2;
			}
			Array.Copy(buffer, start, output, offset, length);
			start += length;
			return num + length;
		}

		public bool NeedsInput()
		{
			return start == end;
		}

		public void SetInput(byte[] buffer, int offset, int length)
		{
			this.buffer = buffer;
			start = offset;
			end = offset + length;
		}

		public void SkipBits(int n)
		{
			bitBuffer >>= n;
			bitsInBuffer -= n;
		}

		public void SkipToByteBoundary()
		{
			bitBuffer >>= bitsInBuffer % 8;
			bitsInBuffer -= bitsInBuffer % 8;
		}
	}
	internal class Match
	{
		private MatchState state;

		private int pos;

		private int len;

		private byte symbol;

		internal MatchState State
		{
			get
			{
				return state;
			}
			set
			{
				state = value;
			}
		}

		internal int Position
		{
			get
			{
				return pos;
			}
			set
			{
				pos = value;
			}
		}

		internal int Length
		{
			get
			{
				return len;
			}
			set
			{
				len = value;
			}
		}

		internal byte Symbol
		{
			get
			{
				return symbol;
			}
			set
			{
				symbol = value;
			}
		}
	}
	internal enum MatchState
	{
		HasSymbol = 1,
		HasMatch,
		HasSymbolAndMatch
	}
	internal class OutputBuffer
	{
		internal struct BufferState
		{
			internal int pos;

			internal uint bitBuf;

			internal int bitCount;
		}

		private byte[] byteBuffer;

		private int pos;

		private uint bitBuf;

		private int bitCount;

		internal int BytesWritten => pos;

		internal int FreeBytes => byteBuffer.Length - pos;

		internal int BitsInBuffer => bitCount / 8 + 1;

		public OutputBuffer()
		{
			byteBuffer = null;
			pos = 0;
		}

		public OutputBuffer(int size)
		{
			byteBuffer = new byte[size];
			pos = 0;
		}

		internal void UpdateBuffer(byte[] output)
		{
			byteBuffer = output;
			pos = 0;
		}

		internal void WriteUInt16(ushort value)
		{
			byteBuffer[pos++] = (byte)value;
			byteBuffer[pos++] = (byte)(value >> 8);
		}

		internal void WriteBits(int n, uint bits)
		{
			bitBuf |= bits << bitCount;
			bitCount += n;
			if (bitCount >= 16)
			{
				byteBuffer[pos++] = (byte)bitBuf;
				byteBuffer[pos++] = (byte)(bitBuf >> 8);
				bitCount -= 16;
				bitBuf >>= 16;
			}
		}

		internal void FlushBits()
		{
			while (bitCount >= 8)
			{
				byteBuffer[pos++] = (byte)bitBuf;
				bitCount -= 8;
				bitBuf >>= 8;
			}
			if (bitCount > 0)
			{
				byteBuffer[pos++] = (byte)bitBuf;
				bitBuf = 0u;
				bitCount = 0;
			}
		}

		internal void WriteBytes(byte[] byteArray, int offset, int count)
		{
			if (bitCount == 0)
			{
				Array.Copy(byteArray, offset, byteBuffer, pos, count);
				pos += count;
			}
			else
			{
				WriteBytesUnaligned(byteArray, offset, count);
			}
		}

		internal void ShiftRightWithCarry(int shift)
		{
			int num = 0;
			for (int i = 0; i < byteBuffer.Length; i++)
			{
				num = (((i < byteBuffer.Length - 1) ? byteBuffer[i + 1] : 0) << 8 - shift) & 0xFF;
				byteBuffer[i] = (byte)((byteBuffer[i] >> shift) | num);
			}
		}

		private void WriteBytesUnaligned(byte[] byteArray, int offset, int count)
		{
			for (int i = 0; i < count; i++)
			{
				byte b = byteArray[offset + i];
				WriteByteUnaligned(b);
			}
		}

		private void WriteByteUnaligned(byte b)
		{
			WriteBits(8, b);
		}

		internal BufferState DumpState()
		{
			BufferState result = default(BufferState);
			result.pos = pos;
			result.bitBuf = bitBuf;
			result.bitCount = bitCount;
			return result;
		}

		internal void RestoreState(BufferState state)
		{
			pos = state.pos;
			bitBuf = state.bitBuf;
			bitCount = state.bitCount;
		}
	}
	internal class OutputWindow
	{
		private const int WindowSize = 262144;

		private const int WindowMask = 262143;

		private byte[] window = new byte[262144];

		private int end;

		private int bytesUsed;

		public int FreeBytes => 262144 - bytesUsed;

		public int AvailableBytes => bytesUsed;

		public void Write(byte b)
		{
			window[end++] = b;
			end &= 262143;
			bytesUsed++;
		}

		public void WriteLengthDistance(int length, int distance)
		{
			bytesUsed += length;
			int num = (end - distance) & 0x3FFFF;
			int num2 = 262144 - length;
			if (num <= num2 && end < num2)
			{
				if (length <= distance)
				{
					Array.Copy(window, num, window, end, length);
					end += length;
				}
				else
				{
					while (length-- > 0)
					{
						window[end++] = window[num++];
					}
				}
			}
			else
			{
				while (length-- > 0)
				{
					window[end++] = window[num++];
					end &= 262143;
					num &= 0x3FFFF;
				}
			}
		}

		public int CopyFrom(InputBuffer input, int length)
		{
			length = Math.Min(Math.Min(length, 262144 - bytesUsed), input.AvailableBytes);
			int num = 262144 - end;
			int num2;
			if (length > num)
			{
				num2 = input.CopyTo(window, end, num);
				if (num2 == num)
				{
					num2 += input.CopyTo(window, 0, length - num);
				}
			}
			else
			{
				num2 = input.CopyTo(window, end, length);
			}
			end = (end + num2) & 0x3FFFF;
			bytesUsed += num2;
			return num2;
		}

		public int CopyTo(byte[] output, int offset, int length)
		{
			int num;
			if (length > bytesUsed)
			{
				num = end;
				length = bytesUsed;
			}
			else
			{
				num = (end - bytesUsed + length) & 0x3FFFF;
			}
			int num2 = length;
			int num3 = length - num;
			if (num3 > 0)
			{
				Array.Copy(window, 262144 - num3, output, offset, num3);
				offset += num3;
				length = num;
			}
			Array.Copy(window, num - length, output, offset, length);
			bytesUsed -= num2;
			return num2;
		}
	}
}
namespace XiaomiWatch.Common.CheckSum
{
	public class Crc32a
	{
		private const uint s_generator = 3988292384u;

		private const uint s_generatorRev = 79764919u;

		private readonly uint[] m_checksumTable = new uint[400]
		{
			281233934u, 654117070u, 3236494948u, 1962469351u, 2422755260u, 1962060297u, 4109789052u, 2495887132u, 3349395785u, 3807498825u,
			4147392729u, 1338337615u, 4210607740u, 4002502406u, 618644983u, 3689026186u, 1737459875u, 1940712725u, 3440507702u, 347392801u,
			1099336126u, 2615281589u, 3211314658u, 694848599u, 1329212063u, 3158202680u, 582062455u, 3104172638u, 4125625679u, 1118998233u,
			474926060u, 283541754u, 901605776u, 918002975u, 4114895749u, 1073303182u, 3506942434u, 2523966937u, 2933149395u, 380654311u,
			3743066953u, 1095588451u, 2639237362u, 988722692u, 3383765722u, 1970405101u, 1340980545u, 2765116599u, 3746584330u, 2104366547u,
			2517091373u, 2831878279u, 1946870839u, 1763425552u, 2408954115u, 2286979222u, 3234308532u, 3847107231u, 4076999156u, 1504655602u,
			1873132995u, 1871481870u, 705489870u, 3459407809u, 1050329215u, 1460915055u, 2486404243u, 1866191211u, 1936657029u, 931955905u,
			1680875607u, 2482893172u, 1861172672u, 1440621832u, 1229359949u, 2085064903u, 3769654547u, 1933804952u, 2146248753u, 606496006u,
			1790000298u, 1106610020u, 3023975831u, 4286056407u, 2267134510u, 4005449710u, 1364627059u, 1630139823u, 4008404916u, 3558536343u,
			3573037851u, 3398536211u, 3058757014u, 2788813225u, 3901870828u, 2830785699u, 3198283787u, 3586986752u, 3573333868u, 658686947u,
			1450613396u, 477167310u, 349956514u, 1838138303u, 1026037143u, 2153226209u, 1760075343u, 707793082u, 3053835523u, 2220503557u,
			421789312u, 2453937816u, 1509474315u, 3180581129u, 571761322u, 1712598131u, 1425984383u, 4127887183u, 2112860310u, 2337309582u,
			906600572u, 3667222800u, 436795693u, 3538776394u, 3840600302u, 3472350342u, 3730709011u, 1295322472u, 2933167942u, 818169416u,
			1811798643u, 1796022755u, 1147720715u, 3560761836u, 1650671278u, 2506975123u, 1424798585u, 2170194889u, 1030305067u, 1429429228u,
			3549763957u, 602434355u, 2519947237u, 358395839u, 3359139214u, 3423244534u, 3189905453u, 2052708254u, 2732626332u, 2956771204u,
			2611102570u, 1055121406u, 4181709867u, 3864969308u, 2649354756u, 759631253u, 2076406079u, 3306972203u, 1576473511u, 3403578673u,
			3920161971u, 3217700248u, 3254749128u, 3603966328u, 1244883722u, 633121664u, 441277445u, 1675847560u, 780358057u, 2889852795u,
			1324818258u, 2900583189u, 964625512u, 1604796583u, 2679038868u, 2624878559u, 422079283u, 3564716311u, 1653280699u, 1714426659u,
			3807116114u, 3687758937u, 2996367699u, 738973898u, 3610221008u, 4266608537u, 4018033122u, 957261294u, 388056539u, 645566222u,
			2928628781u, 421573883u, 2368323155u, 1387175445u, 3754740926u, 3955361152u, 3143971764u, 2082724353u, 2207415306u, 1876323894u,
			1822693170u, 3388173130u, 2260364896u, 2101159392u, 1905662047u, 2179291489u, 1708556750u, 424531005u, 2426215910u, 357172192u,
			1763635124u, 1946010759u, 2678178327u, 3115981619u, 3770918617u, 1290086536u, 2520824205u, 3042038899u, 414353200u, 1601985299u,
			2443601974u, 3554136038u, 472298063u, 3622235860u, 2384954027u, 4086521048u, 2365435015u, 4011305856u, 4291139995u, 2389803319u,
			1634107817u, 3698052795u, 3689835849u, 1146768742u, 1418596261u, 4192916740u, 4127656180u, 1894463512u, 2660508101u, 4289413654u,
			1921300321u, 4261170937u, 4232452119u, 1857592316u, 2646222278u, 511052013u, 945682697u, 3381683596u, 659141913u, 3801415211u,
			2289705036u, 1841379976u, 4282181814u, 3172798148u, 1971856564u, 3828682070u, 2804229525u, 1282594158u, 283374847u, 938584184u,
			3648298964u, 1098846516u, 3071587347u, 3691471520u, 2061950239u, 4287816703u, 4266852197u, 3058876732u, 2299679849u, 509575048u,
			1651019366u, 2760999125u, 2715036407u, 3603788744u, 956268637u, 283308606u, 3295088322u, 1427589593u, 4090159415u, 2013047952u,
			3824421899u, 3420342478u, 3740257181u, 2563893579u, 2443005206u, 1694445974u, 333527421u, 858093951u, 283012781u, 2234441902u,
			1042462242u, 1117668093u, 3155948018u, 2888920921u, 1630588881u, 2310000149u, 3039305972u, 1091953995u, 2582521519u, 3682871310u,
			2683900023u, 1525644018u, 3073775873u, 2124072238u, 3892083435u, 1285909563u, 4184284629u, 560432198u, 3458119844u, 3691631453u,
			2645867771u, 3095337003u, 2492987287u, 4131634899u, 3719928781u, 2203283615u, 4152336757u, 2834032881u, 1578453364u, 950189128u,
			1666641968u, 582012108u, 1313192329u, 1424797300u, 3433594289u, 3810623209u, 3075514454u, 4282355972u, 2016267975u, 2047433384u,
			2144256452u, 1561522058u, 2756713858u, 4283235325u, 3120181997u, 3559377474u, 2319313824u, 504674466u, 2617841381u, 1600396804u,
			2716788073u, 441642512u, 2408821910u, 1561649909u, 3574011185u, 598890365u, 356128985u, 2725706181u, 1951732209u, 2852621813u,
			4193159456u, 308632723u, 330678985u, 996061859u, 313413425u, 1384136257u, 2415065972u, 1789595637u, 4257585567u, 4220917803u,
			1227887628u, 4267745457u, 1639516869u, 4224794590u, 2111562327u, 2914304289u, 572563631u, 3345924233u, 3060969032u, 3539789888u,
			2335503926u, 1522602443u, 2040323447u, 707308852u, 3654138613u, 1496191536u, 496719232u, 3747826733u, 691587227u, 1407621837u,
			384856886u, 694039390u, 330661948u, 1856862383u, 841040195u, 2699436131u, 3814586408u, 645459538u, 2233741967u, 1313940379u,
			731559445u, 523187335u, 3495216835u, 3386524941u, 2943271479u, 501117520u, 1210565532u, 1471750217u, 2998176529u, 3997562999u
		};

		public Crc32a(bool rev = false)
		{
		}

		public uint Get<T>(IEnumerable<T> byteStream)
		{
			try
			{
				return ~byteStream.Aggregate(uint.MaxValue, (uint checksumRegister, T currentByte) => m_checksumTable[(checksumRegister & 0xFF) ^ Convert.ToByte(currentByte)] ^ (checksumRegister >> 8));
			}
			catch (FormatException innerException)
			{
				throw new Exception("Could not read the stream out as bytes.", innerException);
			}
			catch (InvalidCastException innerException2)
			{
				throw new Exception("Could not read the stream out as bytes.", innerException2);
			}
			catch (OverflowException innerException3)
			{
				throw new Exception("Could not read the stream out as bytes.", innerException3);
			}
		}

		public uint Get<T>(IEnumerable<T> byteStream, uint initValue)
		{
			try
			{
				return ~byteStream.Aggregate(initValue, (uint checksumRegister, T currentByte) => m_checksumTable[(checksumRegister & 0xFF) ^ Convert.ToByte(currentByte)] ^ (checksumRegister >> 8));
			}
			catch (FormatException innerException)
			{
				throw new Exception("Could not read the stream out as bytes.", innerException);
			}
			catch (InvalidCastException innerException2)
			{
				throw new Exception("Could not read the stream out as bytes.", innerException2);
			}
			catch (OverflowException innerException3)
			{
				throw new Exception("Could not read the stream out as bytes.", innerException3);
			}
		}

		public uint GetZero<T>(IEnumerable<T> byteStream)
		{
			try
			{
				uint seed = 0u;
				return ~byteStream.Aggregate(seed, (uint checksumRegister, T currentByte) => m_checksumTable[(checksumRegister & 0xFF) ^ Convert.ToByte(currentByte)] ^ (checksumRegister >> 8));
			}
			catch (FormatException innerException)
			{
				throw new Exception("Could not read the stream out as bytes.", innerException);
			}
			catch (InvalidCastException innerException2)
			{
				throw new Exception("Could not read the stream out as bytes.", innerException2);
			}
			catch (OverflowException innerException3)
			{
				throw new Exception("Could not read the stream out as bytes.", innerException3);
			}
		}

		public uint GetOTA<T>(IEnumerable<T> byteStream)
		{
			try
			{
				uint seed = 0u;
				return byteStream.Aggregate(seed, (uint checksumRegister, T currentByte) => m_checksumTable[(checksumRegister & 0xFF) ^ Convert.ToByte(currentByte)] ^ (checksumRegister >> 8));
			}
			catch (FormatException innerException)
			{
				throw new Exception("Could not read the stream out as bytes.", innerException);
			}
			catch (InvalidCastException innerException2)
			{
				throw new Exception("Could not read the stream out as bytes.", innerException2);
			}
			catch (OverflowException innerException3)
			{
				throw new Exception("Could not read the stream out as bytes.", innerException3);
			}
		}
	}
}
namespace XiaomiWatch.Common.App
{
	public class AppHelper
	{
		private static int? appCount;

		public static int GetAppCount()
		{
			if (string.IsNullOrEmpty(PathHelper.PathApp))
			{
				return 0;
			}
			if (appCount.HasValue)
			{
				return appCount.Value;
			}
			appCount = 0;
			if (Directory.Exists(PathHelper.PathApp))
			{
				Console.WriteLine("App found, packing..");
				IEnumerable<string> source = Directory.EnumerateFiles(PathHelper.PathApp, "*", SearchOption.AllDirectories);
				appCount = source.Count();
			}
			return appCount.Value;
		}

		public static uint GetAppActionId(string actionFilename)
		{
			uint num = 0u;
			foreach (string appFile in GetAppFileList())
			{
				if (Path.GetFileName(appFile) == actionFilename)
				{
					return num | 0x5000000u;
				}
				num++;
			}
			return 0u;
		}

		public static IEnumerable<string> GetAppFileList()
		{
			if (Directory.Exists(PathHelper.PathApp))
			{
				return Directory.EnumerateFiles(PathHelper.PathApp, "*", SearchOption.AllDirectories);
			}
			return null;
		}
	}
}
namespace XiaomiWatch.Common.Action
{
	public class ActionFactory
	{
		public static IActionPacker GetPacker(WatchType deviceType)
		{
			switch (deviceType)
			{
			case WatchType.RedmiWatch2:
			case WatchType.RedmiWatch3:
			case WatchType.RedmiBandPro:
			case WatchType.RedmiWatch2Lite:
				return new RedmiWatch3ActionPacker();
			case WatchType.MiBand7Pro:
				return new MiBand7ProActionPacker();
			case WatchType.MiBand8Pro:
			case WatchType.MiWatchS3:
			case WatchType.RedmiWatch4:
			case WatchType.MiBand9:
			case WatchType.MiBand9Pro:
			case WatchType.MiWatchS4:
			case WatchType.RedmiWatch5:
			case WatchType.RedmiWatch5Active:
			case WatchType.RedmiWatch5Lite:
				return new RedmiWatch4ActionPacker();
			case WatchType.MiBand8:
				return new MiBand8ActionPacker();
			default:
				return new DefaultActionPacker();
			}
		}
	}
	public class DefaultActionPacker : IActionPacker
	{
		public int GetActionSize(string actionName)
		{
			throw new NotImplementedException();
		}

		public byte[] Pack(string actionName, byte[] data, uint actionOffset, FaceWidgetImage widget)
		{
			throw new NotImplementedException();
		}

		public byte[] SetElement(byte[] data, uint offset, FaceWidget widget)
		{
			throw new NotImplementedException();
		}
	}
	public interface IActionPacker
	{
		byte[] Pack(string actionName, byte[] data, uint actionOffset, FaceWidgetImage widget);

		int GetActionSize(string actionName);

		byte[] SetElement(byte[] data, uint offset, FaceWidget widget);
	}
	internal class MiBand8ActionPacker : IActionPacker
	{
		public int GetActionSize(string actionName)
		{
			return 48;
		}

		public byte[] Pack(string actionName, byte[] data, uint actionOffset, FaceWidgetImage widget)
		{
			data.SetDWord(actionOffset + 32, widget.ImageId);
			data.SetDWord(actionOffset + 40, 594678784);
			data.SetDWord(actionOffset + 44, AppHelper.GetAppActionId(actionName));
			return data;
		}

		public byte[] SetElement(byte[] data, uint offset, FaceWidget widget)
		{
			data.SetDWord(offset, widget.TargetId);
			data.SetWord(offset + 4, widget.X);
			data.SetWord(offset + 6, widget.Y);
			return data;
		}
	}
	internal class MiBand8ProActionPacker : IActionPacker
	{
		private Dictionary<string, byte[]> actionList = new Dictionary<string, byte[]>
		{
			{
				"steps",
				new byte[6] { 49, 0, 3, 2, 55, 1 }
			},
			{
				"calories",
				new byte[6] { 50, 0, 3, 3, 55, 1 }
			},
			{
				"standing",
				new byte[6] { 51, 0, 3, 4, 55, 1 }
			},
			{
				"moving",
				new byte[6] { 52, 0, 3, 5, 55, 1 }
			},
			{
				"hrm",
				new byte[6] { 53, 0, 3, 6, 87, 0 }
			},
			{
				"spo2",
				new byte[6] { 54, 0, 1, 7, 7, 0 }
			},
			{
				"stress",
				new byte[6] { 55, 0, 1, 8, 55, 0 }
			},
			{
				"sleep",
				new byte[6] { 56, 0, 1, 0, 199, 0 }
			},
			{
				"weather",
				new byte[6] { 49, 48, 3, 11, 23, 2 }
			},
			{
				"alarm",
				new byte[6] { 49, 49, 1, 12, 135, 2 }
			},
			{
				"timer",
				new byte[6] { 49, 50, 1, 12, 103, 2 }
			},
			{
				"stopwatch",
				new byte[6] { 49, 51, 1, 0, 7, 2 }
			},
			{
				"cards",
				new byte[6] { 49, 52, 1, 12, 183, 2 }
			},
			{
				"music",
				new byte[6] { 49, 53, 1, 12, 87, 1 }
			},
			{
				"compass",
				new byte[6] { 50, 48, 1, 0, 135, 1 }
			},
			{
				"calendar",
				new byte[6] { 50, 49, 1, 1, 183, 1 }
			},
			{
				"flashlight",
				new byte[6] { 50, 50, 1, 0, 167, 1 }
			},
			{
				"photo",
				new byte[6] { 50, 51, 1, 0, 199, 1 }
			},
			{
				"findphone",
				new byte[6] { 50, 52, 1, 0, 119, 2 }
			},
			{
				"voice",
				new byte[6] { 53, 50, 1, 0, 211, 2 }
			},
			{
				"wechat",
				new byte[6] { 51, 48, 1, 0, 87, 2 }
			},
			{
				"alipay",
				new byte[6] { 51, 49, 1, 0, 231, 1 }
			}
		};

		public int GetActionSize(string actionName)
		{
			return 56;
		}

		public byte[] Pack(string actionName, byte[] data, uint actionOffset, FaceWidgetImage widget)
		{
			string key = actionName.ToLower();
			if (actionList.ContainsKey(key))
			{
				byte[] source = actionList[key];
				data.SetByteArray(actionOffset, source.Take(2).ToArray());
				data.SetByteArray(actionOffset + 40, source.Skip(2).ToArray());
				data.SetWord(actionOffset + 44, widget.X);
				data.SetWord(actionOffset + 44 + 2, widget.Y);
				data.SetDWord(actionOffset + 36, widget.ImageId);
				data.SetDWord(actionOffset + 48, widget.ImageId);
				data.SetDWord(actionOffset + 52, widget.ImageId);
			}
			return data;
		}

		public byte[] SetElement(byte[] data, uint offset, FaceWidget widget)
		{
			data.SetDWord(offset, widget.ActionId);
			return data;
		}
	}
	internal class MiBand7ProActionPacker : IActionPacker
	{
		private Dictionary<string, byte[]> actionList = new Dictionary<string, byte[]>
		{
			{
				"steps",
				new byte[26]
				{
					49, 0, 3, 0, 1, 0, 0, 0, 2, 0,
					0, 0, 0, 0, 55, 0, 54, 0, 0, 0,
					0, 0, 39, 0, 4, 0
				}
			},
			{
				"calories",
				new byte[26]
				{
					50, 0, 3, 0, 1, 0, 0, 0, 2, 0,
					0, 0, 0, 0, 55, 0, 54, 0, 0, 0,
					0, 0, 39, 0, 4, 0
				}
			},
			{
				"standing",
				new byte[26]
				{
					51, 0, 3, 0, 1, 0, 0, 0, 2, 0,
					0, 0, 0, 0, 55, 0, 54, 0, 0, 0,
					0, 0, 39, 0, 4, 0
				}
			},
			{
				"moving",
				new byte[26]
				{
					52, 0, 3, 0, 1, 0, 0, 0, 2, 0,
					0, 0, 0, 0, 55, 0, 54, 0, 0, 0,
					0, 0, 39, 0, 4, 0
				}
			},
			{
				"hrm",
				new byte[26]
				{
					54, 0, 3, 0, 1, 0, 4, 0, 0, 0,
					0, 0, 0, 0, 57, 0, 64, 0, 0, 0,
					0, 0, 38, 0, 17, 0
				}
			},
			{
				"spo2",
				new byte[6] { 55, 0, 1, 7, 7, 0 }
			},
			{
				"stress",
				new byte[6] { 56, 0, 1, 8, 55, 0 }
			},
			{
				"weather",
				new byte[26]
				{
					49, 50, 3, 0, 1, 0, 4, 0, 0, 0,
					0, 0, 0, 0, 37, 0, 14, 0, 0, 0,
					0, 0, 57, 0, 59, 0
				}
			},
			{
				"alarm",
				new byte[6] { 49, 57, 1, 12, 135, 2 }
			},
			{
				"music",
				new byte[6] { 50, 52, 1, 12, 87, 1 }
			}
		};

		public int GetActionSize(string actionName)
		{
			return 68;
		}

		public byte[] Pack(string actionName, byte[] data, uint actionOffset, FaceWidgetImage widget)
		{
			string key = actionName.ToLower();
			if (actionList.ContainsKey(key))
			{
				byte[] source = actionList[key];
				data.SetByteArray(actionOffset, source.Take(2).ToArray());
				data.SetByteArray(actionOffset + 40, source.Skip(2).ToArray());
				data.SetDWord(actionOffset + 48, widget.ImageId);
				data.SetDWord(actionOffset + 56, widget.ImageId);
				data.SetDWord(actionOffset + 64, widget.ImageId);
			}
			return data;
		}

		public byte[] SetElement(byte[] data, uint offset, FaceWidget widget)
		{
			data.SetDWord(offset, widget.ActionId);
			return data;
		}
	}
	internal class RedmiWatch4ActionPacker : IActionPacker
	{
		private Dictionary<string, byte[]> actionList = new Dictionary<string, byte[]>
		{
			{
				"steps",
				new byte[6] { 49, 0, 1, 0, 51, 1 }
			},
			{
				"calories",
				new byte[6] { 50, 0, 1, 0, 51, 1 }
			},
			{
				"standing",
				new byte[6] { 51, 0, 1, 0, 51, 1 }
			},
			{
				"moving",
				new byte[6] { 52, 0, 1, 0, 51, 1 }
			},
			{
				"hrm",
				new byte[6] { 53, 0, 1, 0, 83, 0 }
			},
			{
				"spo2",
				new byte[6] { 54, 0, 1, 0, 227, 0 }
			},
			{
				"stress",
				new byte[6] { 55, 0, 1, 0, 51, 0 }
			},
			{
				"sleep",
				new byte[6] { 56, 0, 1, 0, 195, 0 }
			},
			{
				"weather",
				new byte[6] { 49, 48, 5, 0, 19, 2 }
			},
			{
				"alarm",
				new byte[6] { 49, 49, 1, 0, 131, 2 }
			},
			{
				"timer",
				new byte[6] { 49, 50, 1, 0, 99, 2 }
			},
			{
				"stopwatch",
				new byte[6] { 49, 51, 1, 0, 3, 2 }
			},
			{
				"cards",
				new byte[6] { 49, 52, 1, 12, 179, 2 }
			},
			{
				"music",
				new byte[6] { 49, 53, 1, 12, 83, 1 }
			},
			{
				"compass",
				new byte[6] { 50, 48, 1, 0, 131, 1 }
			},
			{
				"scheduler",
				new byte[6] { 50, 49, 0, 0, 179, 1 }
			},
			{
				"flashlight",
				new byte[6] { 50, 50, 1, 0, 163, 1 }
			},
			{
				"photo",
				new byte[6] { 50, 51, 1, 0, 195, 1 }
			},
			{
				"findphone",
				new byte[6] { 50, 52, 1, 0, 115, 2 }
			},
			{
				"breath",
				new byte[6] { 50, 53, 1, 0, 67, 0 }
			},
			{
				"contact",
				new byte[6] { 50, 54, 1, 0, 227, 2 }
			},
			{
				"egg",
				new byte[6] { 50, 55, 1, 0, 51, 3 }
			},
			{
				"todo",
				new byte[6] { 50, 56, 1, 0, 195, 3 }
			},
			{
				"tomato",
				new byte[6] { 50, 57, 1, 0, 163, 3 }
			},
			{
				"worldclock",
				new byte[6] { 53, 48, 1, 0, 179, 3 }
			},
			{
				"phone",
				new byte[6] { 53, 49, 1, 0, 51, 2 }
			},
			{
				"voice",
				new byte[6] { 53, 50, 1, 0, 211, 2 }
			},
			{
				"mihome",
				new byte[6] { 53, 51, 1, 0, 243, 3 }
			},
			{
				"women",
				new byte[6] { 53, 52, 1, 0, 243, 1 }
			},
			{
				"pressure",
				new byte[6] { 53, 53, 1, 0, 51, 0 }
			},
			{
				"vitality",
				new byte[6] { 53, 54, 1, 0, 99, 3 }
			},
			{
				"settings",
				new byte[6] { 53, 55, 1, 0, 99, 1 }
			},
			{
				"launcher",
				new byte[6] { 53, 58, 1, 0, 19, 0 }
			},
			{
				"wechat",
				new byte[6] { 51, 48, 1, 0, 83, 2 }
			},
			{
				"alipay",
				new byte[6] { 51, 49, 1, 0, 227, 1 }
			},
			{
				"checktool",
				new byte[6] { 52, 48, 1, 0, 19, 4 }
			},
			{
				"calendar",
				new byte[6] { 52, 49, 1, 0, 83, 4 }
			}
		};

		public int GetActionSize(string actionName)
		{
			return 56;
		}

		public byte[] Pack(string actionName, byte[] data, uint actionOffset, FaceWidgetImage widget)
		{
			string key = actionName.ToLower();
			if (actionList.ContainsKey(key))
			{
				byte[] source = actionList[key];
				data.SetByteArray(actionOffset, source.Take(2).ToArray());
				data.SetByteArray(actionOffset + 40, source.Skip(2).ToArray());
				data.SetDWord(actionOffset + 48, widget.ImageId);
				data.SetWord(actionOffset + 52, widget.Width);
				data.SetWord(actionOffset + 52 + 2, widget.Height);
			}
			return data;
		}

		public byte[] SetElement(byte[] data, uint offset, FaceWidget widget)
		{
			data.SetDWord(offset, widget.ActionId);
			return data;
		}
	}
	internal class RedmiWatch3ActionPacker : IActionPacker
	{
		private Dictionary<string, byte[]> actionList = new Dictionary<string, byte[]>
		{
			{
				"steps",
				new byte[6] { 49, 0, 1, 1, 55, 1 }
			},
			{
				"calories",
				new byte[6] { 50, 0, 1, 2, 55, 1 }
			},
			{
				"standing",
				new byte[6] { 51, 0, 1, 3, 55, 1 }
			},
			{
				"moving",
				new byte[6] { 52, 0, 1, 4, 55, 1 }
			},
			{
				"hrm",
				new byte[6] { 54, 0, 1, 6, 87, 0 }
			},
			{
				"spo2",
				new byte[6] { 55, 0, 1, 7, 7, 0 }
			},
			{
				"stress",
				new byte[6] { 56, 0, 1, 8, 55, 0 }
			},
			{
				"weather",
				new byte[6] { 49, 50, 1, 11, 23, 2 }
			},
			{
				"alarm",
				new byte[6] { 49, 57, 1, 12, 135, 2 }
			},
			{
				"music",
				new byte[6] { 50, 52, 1, 12, 87, 1 }
			},
			{
				"compass",
				new byte[6] { 57, 49, 1, 0, 135, 1 }
			},
			{
				"wechat",
				new byte[6] { 57, 50, 1, 0, 87, 2 }
			},
			{
				"8703",
				new byte[6] { 57, 51, 1, 0, 135, 3 }
			}
		};

		public int GetActionSize(string actionName)
		{
			return 56;
		}

		public byte[] Pack(string actionName, byte[] data, uint actionOffset, FaceWidgetImage widget)
		{
			string key = actionName.ToLower();
			if (actionList.ContainsKey(key))
			{
				byte[] source = actionList[key];
				data.SetByteArray(actionOffset, source.Take(2).ToArray());
				data.SetByteArray(actionOffset + 40, source.Skip(2).ToArray());
				data.SetWord(actionOffset + 44, widget.X);
				data.SetWord(actionOffset + 44 + 2, widget.Y);
				data.SetDWord(actionOffset + 36, widget.ImageId);
				data.SetDWord(actionOffset + 48, widget.ImageId);
				data.SetDWord(actionOffset + 52, widget.ImageId);
			}
			return data;
		}

		public byte[] SetElement(byte[] data, uint offset, FaceWidget widget)
		{
			data.SetDWord(offset, widget.ActionId);
			return data;
		}
	}
}
