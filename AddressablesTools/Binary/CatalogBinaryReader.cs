using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace AddressablesTools.Binary
{
    internal class CatalogBinaryReader : BinaryReader
    {
        public int Version { get; set; } = 1;
        // are the parts of dynamic strings stored last to first?
        public bool ReversedDynamicStrings { get; set; } = false;

        private readonly Dictionary<uint, object> _objCache = [];

        public CatalogBinaryReader(Stream input) : base(input) { }

        public T CacheAndReturn<T>(uint offset, T obj)
        {
            _objCache[offset] = obj;
            return obj;
        }

        public bool TryGetCachedObject<T>(uint offset, out T typedObj)
        {
            if (_objCache.TryGetValue(offset, out object obj))
            {
                typedObj = (T)obj;
                return true;
            }

            typedObj = default;
            return false;
        }

        private string ReadBasicString(long offset, bool unicode)
        {
            BaseStream.Position = offset - 4;
            int length = ReadInt32();
            byte[] data = ReadBytes(length);
            if (unicode)
            {
                return Encoding.Unicode.GetString(data);
            }
            else
            {
                return Encoding.ASCII.GetString(data);
            }
        }

        private List<string> ReadDynamicStringParts(long offset)
        {
            BaseStream.Position = offset;

            List<string> partStrs = new List<string>();
            while (true)
            {
                long partStringOffset = ReadUInt32();
                long nextPartOffset = ReadUInt32();

                partStrs.Add(ReadEncodedString((uint)partStringOffset)); // which seperator?

                if (nextPartOffset == uint.MaxValue)
                {
                    break;
                }

                BaseStream.Position = nextPartOffset;
            }

            return partStrs;
        }

        private string ReadDynamicString(long offset, char sep)
        {
            List<string> partStrs = ReadDynamicStringParts(offset);
            if (partStrs.Count == 1)
                return partStrs[0];

            if (ReversedDynamicStrings)
                return string.Join(sep, partStrs.AsEnumerable().Reverse());
            else
                return string.Join(sep, partStrs);
        }

        public string ReadEncodedString(uint encodedOffset, char dynstrSep = '\0')
        {
            if (encodedOffset == uint.MaxValue)
            {
                return null;
            }

            if (TryGetCachedObject(encodedOffset, out string cachedStr))
            {
                return cachedStr;
            }

            bool unicode = (encodedOffset & 0x80000000) != 0;
            bool dynamicString = (encodedOffset & 0x40000000) != 0 && dynstrSep != '\0';
            long offset = encodedOffset & 0x3fffffff;

            if (!dynamicString)
            {
                return CacheAndReturn((uint)offset, ReadBasicString(offset, unicode));
            }
            else
            {
                return CacheAndReturn((uint)offset, ReadDynamicString(offset, dynstrSep));
            }
        }

        // version 2+ is always reversed, but version 1 can be either depending on the
        // addressables release (1.21.18 and 1.28.0-1.29.0 are reversed, others are not)
        // and nothing in the header says which. version 1 always has full assembly names
        // (Name, Version=0.0.0.0, Culture=neutral, ...) so we can use the first one
        // we have to check which order makes sense.
        public void DetectDynamicStringOrder(uint objInitDataOffset)
        {
            if (Version > 1)
            {
                ReversedDynamicStrings = true;
                return;
            }

            BaseStream.Position = objInitDataOffset + 4; // skip id
            BaseStream.Position = ReadUInt32(); // object type
            uint assemblyNameOffset = ReadUInt32();
            if (assemblyNameOffset == uint.MaxValue || (assemblyNameOffset & 0x40000000) == 0)
            {
                ReversedDynamicStrings = false;
                return;
            }

            List<string> partStrs = ReadDynamicStringParts(assemblyNameOffset & 0x3fffffff);
            int versionIndex = partStrs.FindIndex(s => s.Contains("Version="));
            int cultureIndex = partStrs.FindIndex(s => s.Contains("Culture="));
            ReversedDynamicStrings = cultureIndex != -1 && cultureIndex < versionIndex;
        }

        public uint[] ReadOffsetArray(uint encodedOffset)
        {
            if (encodedOffset == uint.MaxValue)
            {
                return [];
            }

            if (TryGetCachedObject(encodedOffset, out uint[] cachedArr))
            {
                return cachedArr;
            }

            BaseStream.Position = encodedOffset - 4;
            int byteSize = ReadInt32();
            if (byteSize % 4 != 0)
            {
                throw new InvalidDataException("Array size must be a multiple of 4");
            }

            int elemCount = byteSize / 4;
            uint[] result = new uint[elemCount];
            for (int i = 0; i < elemCount; i++)
            {
                result[i] = ReadUInt32();
            }

            return CacheAndReturn(encodedOffset, result);
        }

        public T ReadCustom<T>(uint offset, Func<T> fetchFunc)
        {
            if (!TryGetCachedObject(offset, out T v))
            {
                v = fetchFunc();
                _objCache[offset] = v;
            }

            return v;
        }
    }
}
