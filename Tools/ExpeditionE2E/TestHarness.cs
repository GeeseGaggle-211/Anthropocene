using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Xml;
using System.Xml.Linq;
using Anthropocene.Simulation;

namespace Anthropocene.ExpeditionE2E
{
    internal sealed class E2EAssertionException : Exception
    {
        public E2EAssertionException(string message) : base(message) { }
    }

    internal enum TestOutcome
    {
        Pass,
        Fail,
        Crash
    }

    internal sealed class E2ETestCase
    {
        public readonly string Id;
        public readonly int Tier;
        public readonly string Feature;
        public readonly string Name;
        public readonly Action Run;

        public E2ETestCase(string id, int tier, string feature, string name, Action run)
        {
            Id = id;
            Tier = tier;
            Feature = feature;
            Name = name;
            Run = run;
        }
    }

    internal sealed class TestResult
    {
        public int Index;
        public string Id;
        public int Tier;
        public string Feature;
        public string Name;
        public TestOutcome Outcome;
        public double ElapsedMs;
        public string Message;
    }

    internal static class Assert
    {
        public static bool IsFinite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);

        public static void True(bool condition, string message)
        {
            if (!condition)
                throw new E2EAssertionException(message);
        }

        public static void False(bool condition, string message)
        {
            if (condition)
                throw new E2EAssertionException(message);
        }

        public static void Check(bool condition, string message) => True(condition, message);

        public static void Fail(string message) => throw new E2EAssertionException(message);

        public static void NotNull(object value, string message)
        {
            if (value == null)
                throw new E2EAssertionException(message);
        }

        public static void Null(object value, string message)
        {
            if (value != null)
                throw new E2EAssertionException($"{message} (got non-null {value.GetType().Name})");
        }

        public static void Finite(double value, string message)
        {
            if (!IsFinite(value))
                throw new E2EAssertionException($"{message} (non-finite value: {value.ToString("R", CultureInfo.InvariantCulture)})");
        }

        public static void Equal<T>(T actual, T expected, string message)
        {
            if (!EqualityComparer<T>.Default.Equals(actual, expected))
                throw new E2EAssertionException($"{message} (expected={expected}, actual={actual})");
        }

        public static void NotEqual<T>(T actual, T unexpected, string message)
        {
            if (EqualityComparer<T>.Default.Equals(actual, unexpected))
                throw new E2EAssertionException($"{message} (unexpectedly equal to {unexpected})");
        }

        public static void Greater(double actual, double bound, string message)
        {
            if (!IsFinite(actual) || !(actual > bound))
                throw new E2EAssertionException($"{message} (actual={actual.ToString("G12", CultureInfo.InvariantCulture)}, expected > {bound.ToString("G12", CultureInfo.InvariantCulture)})");
        }

        public static void Less(double actual, double bound, string message)
        {
            if (!IsFinite(actual) || !(actual < bound))
                throw new E2EAssertionException($"{message} (actual={actual.ToString("G12", CultureInfo.InvariantCulture)}, expected < {bound.ToString("G12", CultureInfo.InvariantCulture)})");
        }

        public static void AtLeast(double actual, double bound, string message)
        {
            if (!IsFinite(actual) || !(actual >= bound))
                throw new E2EAssertionException($"{message} (actual={actual.ToString("G12", CultureInfo.InvariantCulture)}, expected >= {bound.ToString("G12", CultureInfo.InvariantCulture)})");
        }

        public static void AtMost(double actual, double bound, string message)
        {
            if (!IsFinite(actual) || !(actual <= bound))
                throw new E2EAssertionException($"{message} (actual={actual.ToString("G12", CultureInfo.InvariantCulture)}, expected <= {bound.ToString("G12", CultureInfo.InvariantCulture)})");
        }

        public static void Near(double actual, double expected, double absTolerance, string message)
            => NearAbs(actual, expected, absTolerance, message);

        public static void NearAbs(double actual, double expected, double absTolerance, string message)
        {
            if (!IsFinite(actual) || !IsFinite(expected) || !IsFinite(absTolerance) || absTolerance < 0.0)
                throw new E2EAssertionException($"{message} (non-finite or invalid tolerance: actual={actual.ToString("R", CultureInfo.InvariantCulture)}, expected={expected.ToString("R", CultureInfo.InvariantCulture)}, tol={absTolerance.ToString("R", CultureInfo.InvariantCulture)})");
            double diff = Math.Abs(actual - expected);
            if (diff > absTolerance)
                throw new E2EAssertionException($"{message} (actual={actual.ToString("G17", CultureInfo.InvariantCulture)}, expected={expected.ToString("G17", CultureInfo.InvariantCulture)}, diff={diff.ToString("G6", CultureInfo.InvariantCulture)} > {absTolerance.ToString("G6", CultureInfo.InvariantCulture)})");
        }

        public static void NearRelative(double actual, double expected, double relTolerance, string message)
        {
            if (!IsFinite(actual) || !IsFinite(expected) || !IsFinite(relTolerance) || relTolerance < 0.0)
                throw new E2EAssertionException($"{message} (non-finite or invalid tolerance)");
            if (expected == 0.0)
                throw new E2EAssertionException($"{message} (NearRelative requires non-zero expected)");
            double diff = Math.Abs(actual - expected);
            if (diff > relTolerance * Math.Abs(expected))
                throw new E2EAssertionException($"{message} (actual={actual.ToString("G17", CultureInfo.InvariantCulture)}, expected={expected.ToString("G17", CultureInfo.InvariantCulture)}, relErr={(diff / Math.Abs(expected)).ToString("G6", CultureInfo.InvariantCulture)} > {relTolerance.ToString("G6", CultureInfo.InvariantCulture)})");
        }

        public static void Contains(string text, string substring, string message)
        {
            if (string.IsNullOrEmpty(text) || text.IndexOf(substring, StringComparison.OrdinalIgnoreCase) < 0)
                throw new E2EAssertionException($"{message} (missing '{substring}' in '{Truncate(text, 240)}')");
        }

        public static void NotContains(string text, string substring, string message)
        {
            if (!string.IsNullOrEmpty(text) && text.IndexOf(substring, StringComparison.OrdinalIgnoreCase) >= 0)
                throw new E2EAssertionException($"{message} (unexpectedly found '{substring}' in '{Truncate(text, 240)}')");
        }

        public static void Throws<TException>(Action action, string message) where TException : Exception
        {
            try
            {
                action();
            }
            catch (TException)
            {
                return;
            }
            catch (Exception ex)
            {
                throw new E2EAssertionException($"{message} (expected {typeof(TException).Name}, got {ex.GetType().Name}: {ex.Message})");
            }
            throw new E2EAssertionException($"{message} (expected {typeof(TException).Name}, but no exception was thrown)");
        }

        private static string Truncate(string s, int max)
        {
            if (s == null) return "<null>";
            string flat = s.Replace("\r", " ").Replace("\n", " | ");
            return flat.Length <= max ? flat : flat.Substring(0, max) + "...";
        }
    }

    internal static class ConfigLoader
    {
        public static string CliResourcesRoot;
        private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions { IncludeFields = true };

        public static string ResolveResourcesRoot(string explicitOverride = null)
        {
            string candidate = explicitOverride ?? CliResourcesRoot;
            if (!string.IsNullOrEmpty(candidate))
            {
                if (!Directory.Exists(candidate))
                    throw new DirectoryNotFoundException($"Explicit resources root directory does not exist: '{candidate}'.");
                return candidate;
            }

            string env = Environment.GetEnvironmentVariable("ANTHROPOCENE_RESOURCES_ROOT");
            if (!string.IsNullOrEmpty(env) && Directory.Exists(env))
                return env;

            string outRes = Path.Combine(AppContext.BaseDirectory, "Resources");
            if (Directory.Exists(outRes))
                return outRes;

            string baked = Assembly.GetExecutingAssembly()
                .GetCustomAttributes<AssemblyMetadataAttribute>()
                .FirstOrDefault(a => a.Key == "ResourcesRoot")?.Value;
            if (!string.IsNullOrEmpty(baked) && Directory.Exists(baked))
                return baked;

            string dir = Directory.GetCurrentDirectory();
            for (int i = 0; i < 8 && dir != null; i++)
            {
                string found = Path.Combine(dir, "Assets", "_Anthropocene", "Resources");
                if (Directory.Exists(found))
                    return found;
                dir = Directory.GetParent(dir)?.FullName;
            }

            throw new DirectoryNotFoundException("Could not locate Assets/_Anthropocene/Resources.");
        }

        public static string ReadProfileText(string fileName, string resourcesRoot = null)
        {
            string path = Path.Combine(ResolveResourcesRoot(resourcesRoot), fileName);
            return File.ReadAllText(path);
        }

        public static SimulationConfig LoadProfile(string fileName = "CivicGovernanceOpeningConfig.json", string resourcesRoot = null)
        {
            string text = ReadProfileText(fileName, resourcesRoot);
            var cfg = JsonSerializer.Deserialize<SimulationConfig>(text, JsonOptions);
            Assert.NotNull(cfg, $"Deserializing {fileName} returned null SimulationConfig.");
            cfg.Validate();
            return cfg;
        }

        public static ResourceGenerationOptions LoadResourceOptions(string resourcesRoot = null)
        {
            string text = ReadProfileText("ResourceGenerationConfig.json", resourcesRoot);
            var opts = JsonSerializer.Deserialize<ResourceGenerationOptions>(text, JsonOptions);
            Assert.NotNull(opts, "Deserializing ResourceGenerationConfig.json returned null ResourceGenerationOptions.");
            opts.Validate();
            return opts;
        }
    }

    internal static class SaveRoundTrip
    {
        public static WorldState Clone(WorldState world)
        {
            byte[] bytes = SaveCodec.Save(world);
            return SaveCodec.Load(bytes);
        }

        public static string Fingerprint(WorldState world) => SaveCodec.Fingerprint(world);
    }

    internal static class SaveXmlTools
    {
        public static readonly HashSet<string> AllExpeditionElementNames = new HashSet<string>(StringComparer.Ordinal)
        {
            "Expeditions",
            "ExpeditionPolicy",
            "ExpeditionReports",
            "SurveyMemory",
            "ScoutObjective",
            "ScoutTargetTile",
            "ScoutHomeReturn",
            "Material",
            "DiscoveredDays",
            "SurveyedDays",
            "ObservedBand"
        };

        private static readonly HashSet<string> ContainerElementNames = new HashSet<string>(StringComparer.Ordinal)
        {
            "WorldState",
            "Config",
            "Camps",
            "Camp",
            "Societies",
            "Society",
            "Hunters",
            "Hunter",
            "History",
            "TurnRecord",
            "MaterialKnowledge"
        };

        private static byte[] Unzip(byte[] compressed)
        {
            using (var src = new MemoryStream(compressed))
            using (var zip = new GZipStream(src, CompressionMode.Decompress))
            using (var dst = new MemoryStream())
            {
                zip.CopyTo(dst);
                return dst.ToArray();
            }
        }

        private static byte[] Zip(byte[] raw)
        {
            using (var dst = new MemoryStream())
            {
                using (var zip = new GZipStream(dst, CompressionLevel.Fastest, true))
                    zip.Write(raw, 0, raw.Length);
                return dst.ToArray();
            }
        }

        private static void UnpackEnvelope(byte[] savedBytes, out string magic, out bool extended64, out byte[] metaBytes, out byte[] tail)
        {
            byte[] raw = Unzip(savedBytes);
            using (var input = new MemoryStream(raw))
            using (var reader = new BinaryReader(input))
            {
                magic = reader.ReadString();
                extended64 = string.Equals(magic, "ANTHROPOCENE-12", StringComparison.Ordinal);
                long metaLen = extended64 ? reader.ReadInt64() : reader.ReadInt32();
                if (metaLen < 0 || metaLen > int.MaxValue)
                    throw new InvalidDataException("Unexpected save metadata length: " + metaLen);
                metaBytes = reader.ReadBytes((int)metaLen);
                tail = reader.ReadBytes((int)(input.Length - input.Position));
            }
        }

        private static byte[] PackEnvelope(string magic, bool extended64, byte[] newMeta, byte[] tail)
        {
            using (var outPayload = new MemoryStream())
            {
                using (var writer = new BinaryWriter(outPayload))
                {
                    writer.Write(magic);
                    if (extended64) writer.Write((long)newMeta.Length);
                    else writer.Write(newMeta.Length);
                    writer.Write(newMeta);
                    writer.Write(tail);
                    writer.Flush();
                }
                return Zip(outPayload.ToArray());
            }
        }

        private static void CopyFilteredBinaryXml(XmlDictionaryReader reader, XmlDictionaryWriter writer, HashSet<string> targets)
        {
            while (!reader.EOF)
            {
                if (reader.NodeType == XmlNodeType.Element)
                {
                    if (targets.Contains(reader.LocalName))
                    {
                        reader.Skip();
                        continue;
                    }
                    if (!ContainerElementNames.Contains(reader.LocalName))
                    {
                        writer.WriteNode(reader, false);
                        continue;
                    }

                    bool isEmpty = reader.IsEmptyElement;
                    writer.WriteStartElement(reader.Prefix, reader.LocalName, reader.NamespaceURI);
                    if (reader.HasAttributes)
                    {
                        for (int i = 0; i < reader.AttributeCount; i++)
                        {
                            reader.MoveToAttribute(i);
                            writer.WriteAttributeString(reader.Prefix, reader.LocalName, reader.NamespaceURI, reader.Value);
                        }
                        reader.MoveToElement();
                    }
                    reader.Read();
                    if (!isEmpty)
                    {
                        while (!reader.EOF && reader.NodeType != XmlNodeType.EndElement)
                            CopyFilteredBinaryXml(reader, writer, targets);
                        if (reader.NodeType == XmlNodeType.EndElement)
                            reader.Read();
                    }
                    writer.WriteEndElement();
                }
                else if (reader.NodeType == XmlNodeType.EndElement)
                {
                    break;
                }
                else
                {
                    reader.Read();
                }
            }
        }

        public static byte[] StripElements(byte[] savedBytes, HashSet<string> elementNames)
        {
            UnpackEnvelope(savedBytes, out string magic, out bool extended64, out byte[] metaBytes, out byte[] tail);
            byte[] newMeta;
            using (var xmlReader = XmlDictionaryReader.CreateBinaryReader(metaBytes, XmlDictionaryReaderQuotas.Max))
            using (var metaOut = new MemoryStream())
            {
                using (var xmlWriter = XmlDictionaryWriter.CreateBinaryWriter(metaOut, null, null, false))
                {
                    xmlReader.MoveToContent();
                    CopyFilteredBinaryXml(xmlReader, xmlWriter, elementNames);
                    xmlWriter.Flush();
                }
                newMeta = metaOut.ToArray();
            }
            return PackEnvelope(magic, extended64, newMeta, tail);
        }

        public static byte[] TransformXml(byte[] savedBytes, Action<XDocument> mutator)
        {
            UnpackEnvelope(savedBytes, out string magic, out bool extended64, out byte[] metaBytes, out byte[] tail);
            XDocument doc;
            using (var xmlReader = XmlDictionaryReader.CreateBinaryReader(metaBytes, XmlDictionaryReaderQuotas.Max))
                doc = XDocument.Load(xmlReader);

            mutator(doc);

            byte[] newMeta;
            using (var metaOut = new MemoryStream())
            {
                using (var xmlWriter = XmlDictionaryWriter.CreateBinaryWriter(metaOut, null, null, false))
                    doc.Save(xmlWriter);
                newMeta = metaOut.ToArray();
            }
            return PackEnvelope(magic, extended64, newMeta, tail);
        }

        public static XElement FindFirst(XDocument doc, string localName)
        {
            var el = doc.Descendants().FirstOrDefault(e => string.Equals(e.Name.LocalName, localName, StringComparison.Ordinal));
            Assert.NotNull(el, $"Expected XML element '{localName}' in saved WorldState metadata.");
            return el;
        }
    }

    internal static class ObservationInspector
    {
        public static bool ContainsExactNumber(string json, double value, double tolerance = 1e-9)
        {
            using (var doc = JsonDocument.Parse(json))
                return ContainsExactNumber(doc.RootElement, value, tolerance);
        }

        private static bool ContainsExactNumber(JsonElement e, double value, double tolerance)
        {
            switch (e.ValueKind)
            {
                case JsonValueKind.Number:
                    return e.TryGetDouble(out double d) && Math.Abs(d - value) <= tolerance * Math.Max(1.0, Math.Abs(value));
                case JsonValueKind.Object:
                    foreach (var p in e.EnumerateObject())
                        if (ContainsExactNumber(p.Value, value, tolerance)) return true;
                    return false;
                case JsonValueKind.Array:
                    foreach (var x in e.EnumerateArray())
                        if (ContainsExactNumber(x, value, tolerance)) return true;
                    return false;
                default:
                    return false;
            }
        }
    }
}
