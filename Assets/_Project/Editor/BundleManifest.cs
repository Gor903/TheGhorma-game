using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace Hidden.Editor
{
    // The manifest inside a bundle is aapt's XmlNode message, read here field by field so no tool is needed on the build machine.
    public sealed class BundleManifest
    {
        // Field numbers of XmlNode, XmlElement and XmlAttribute in aapt2's Resources.proto.
        const int NodeElement = 1;
        const int ElementName = 3, ElementAttribute = 4, ElementChild = 5;
        const int AttributeName = 2, AttributeValue = 3;

        const int Varint = 0, Fixed64 = 1, Bytes = 2, Fixed32 = 5;

        readonly List<(string Name, Dictionary<string, string> Attributes)> elements = new List<(string, Dictionary<string, string>)>();

        public BundleManifest(byte[] xmlNode) => ReadNode(new ArraySegment<byte>(xmlNode));

        public string Package => Value("manifest", "package");
        public string VersionCode => Value("manifest", "versionCode");
        public bool Debuggable => (Value("application", "debuggable") ?? "false") != "false";

        public string[] Permissions => elements.Where(e => e.Name.StartsWith("uses-permission", StringComparison.Ordinal))
            .Select(e => e.Attributes.TryGetValue("name", out string name) ? name : "").Distinct().ToArray();

        public string[] MetaData(string name) => elements.Where(e => e.Name == "meta-data" && e.Attributes.TryGetValue("name", out string n) && n == name)
            .Select(e => e.Attributes.TryGetValue("value", out string v) ? v : "").ToArray();

        string Value(string element, string attribute) =>
            elements.Where(e => e.Name == element).Select(e => e.Attributes.TryGetValue(attribute, out string v) ? v : null).FirstOrDefault();

        void ReadNode(ArraySegment<byte> node)
        {
            foreach ((int field, ArraySegment<byte> body) in Fields(node))
                if (field == NodeElement) ReadElement(body);
        }

        void ReadElement(ArraySegment<byte> element)
        {
            string name = "";
            var attributes = new Dictionary<string, string>();
            var children = new List<ArraySegment<byte>>();
            foreach ((int field, ArraySegment<byte> body) in Fields(element))
            {
                if (field == ElementName) name = Text(body);
                else if (field == ElementChild) children.Add(body);
                else if (field == ElementAttribute)
                {
                    string key = "", value = "";
                    foreach ((int part, ArraySegment<byte> text) in Fields(body))
                    {
                        if (part == AttributeName) key = Text(text);
                        else if (part == AttributeValue) value = Text(text);
                    }
                    attributes[key] = value;
                }
            }
            elements.Add((name, attributes));
            foreach (ArraySegment<byte> child in children) ReadNode(child);
        }

        static string Text(ArraySegment<byte> body) => Encoding.UTF8.GetString(body.Array, body.Offset, body.Count);

        static IEnumerable<(int Field, ArraySegment<byte> Body)> Fields(ArraySegment<byte> message)
        {
            int at = message.Offset, end = message.Offset + message.Count;
            while (at < end)
            {
                ulong key = Number(message.Array, ref at, end);
                int size;
                switch ((int)(key & 7))
                {
                    case Varint: Number(message.Array, ref at, end); continue;
                    case Fixed64: at += 8; continue;
                    case Fixed32: at += 4; continue;
                    case Bytes: size = checked((int)Number(message.Array, ref at, end)); break;
                    default: throw new InvalidDataException("The bundle's manifest is not the message it should be.");
                }
                if (size > end - at) throw new InvalidDataException("The bundle's manifest is cut short.");
                yield return ((int)(key >> 3), new ArraySegment<byte>(message.Array, at, size));
                at += size;
            }
        }

        static ulong Number(byte[] data, ref int at, int end)
        {
            ulong value = 0;
            for (int shift = 0; shift < 64; shift += 7)
            {
                if (at >= end) throw new InvalidDataException("The bundle's manifest is cut short.");
                byte b = data[at++];
                value |= (ulong)(b & 0x7f) << shift;
                if (b < 0x80) return value;
            }
            throw new InvalidDataException("The bundle's manifest has a number that is too long.");
        }
    }
}
