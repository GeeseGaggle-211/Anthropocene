using System;
using System.Buffers.Binary;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Runtime.Serialization;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Anthropocene.Simulation
{
    public static class SaveCodec
    {
        private const string Magic = "ANTHROPOCENE-11";
        internal const string UnifiedMagic = "ANTHROPOCENE-16";
        private const string LegacyMagic12 = "ANTHROPOCENE-12";
        private const string LegacyMagic13 = "ANTHROPOCENE-13";
        private const string LegacyMagic14 = "ANTHROPOCENE-14";
        private const string LegacyMagic15 = "ANTHROPOCENE-15";
        private const string LegacyMagic10 = "ANTHROPOCENE-10", LegacyMagic9 = "ANTHROPOCENE-9", LegacyMagic8 = "ANTHROPOCENE-8";
        internal const ushort UnifiedMaskInt64Metadata = 1;
        // Shared writer/reader policy; this is a streaming byte limit, never an
        // allocation size. Unified envelope 16 extends metadata length to Int64.
        internal const long MaximumMetadataBytes = 8L * 1024 * 1024 * 1024;
        private const int MaximumLegacyHeaderBytes = 512 * 1024 * 1024;
        private static DataContractSerializer Serializer(Type type) => new DataContractSerializer(type, new DataContractSerializerSettings { MaxItemsInObjectGraph = int.MaxValue });
        public static byte[] Save(WorldState world)
        {
            using (var output = new MemoryStream())
            {
                Save(world, output);
                return output.ToArray();
            }
        }
        // File/network callers need not retain a second compressed-save array.
        // The caller owns the stream; the committed world must remain locked.
        public static void Save(WorldState world, Stream destination)
        {
            FisheryState.Normalize(world);
            NormalizePhysicalContactTimes(world);
            ValidateCampExtensionFields(world);
            RequireBoundOwnership(world);
            using (var zip = new GZipStream(destination, CompressionLevel.Fastest, true)) WritePayload(zip, world);
        }
        private static void RequireBoundOwnership(WorldState world)
        {
            var owners = world.Societies.ToDictionary(s => s.Id);
            if (world.Camps.Any(c => !owners.TryGetValue(c.SocietyId, out var owner) || !ReferenceEquals(c.People, owner))) throw new InvalidOperationException("Bind society ownership at the world-construction boundary before saving.");
        }
        internal static bool UsesUnifiedEnvelope(WorldState world)
        {
            if (world?.Config != null && world.Config.UsesSave16Extensions()) return true;
            if (world?.Camps != null)
            {
                for (int i = 0; i < world.Camps.Count; i++)
                {
                    var c = world.Camps[i];
                    if (c == null) continue;
                    if (c.PhysicalClothingPerCapita.HasValue || c.SettledExpectationEstablished || c.SettlingYears != 0 || c.SiteYears != 0)
                        return true;
                }
            }
            return false;
        }
        private static void ValidateCampExtensionFields(WorldState world)
        {
            if (world?.Camps == null) return;
            foreach (var camp in world.Camps)
            {
                if (camp == null) continue;
                if (camp.ParentCampId < -1)
                    throw new InvalidDataException("Invalid parent camp identity.");
                if (camp.PhysicalClothingPerCapita.HasValue)
                {
                    double value = camp.PhysicalClothingPerCapita.Value;
                    if (double.IsNaN(value) || double.IsInfinity(value) || value < 0 || value > 1)
                        throw new InvalidDataException("Invalid physical clothing coverage.");
                }
                if (double.IsNaN(camp.SettlingYears) || double.IsInfinity(camp.SettlingYears) || camp.SettlingYears < 0 ||
                    double.IsNaN(camp.SiteYears) || double.IsInfinity(camp.SiteYears) || camp.SiteYears < 0)
                    throw new InvalidDataException("Invalid settling tenure.");
            }
        }
        // The uncompressed save payload. Save compresses it; Fingerprint hashes
        // it directly, so state hashing never depends on compressor output or cost.
        private static void WritePayload(Stream destination, WorldState world)
        {
            using (var buffered = new BufferedStream(destination, 65536))
            using (var writer = new BinaryWriter(buffered))
            {
                // Geography dominates the save. Fixed primitive records avoid reflection and repeated XML member names for every tile.
                var metadata = CopyWithoutTiles(world, true);
                bool unified = UsesUnifiedEnvelope(world);
                // Count then emit the same committed graph. Two linear passes
                // avoid a metadata-sized array or temporary file, and preserve
                // envelope-11 payloads/fingerprints below the Int32 boundary when opt-in flags are off.
                long length;
                using (var counter = new MetadataWriteStream(null, MaximumMetadataBytes))
                {
                    WriteMetadata(counter, metadata); length = counter.Length;
                }
                WriteMetadataPrefix(writer, length, unified);
                using (var emitted = new MetadataWriteStream(buffered, length))
                {
                    WriteMetadata(emitted, metadata);
                    if (emitted.Length != length) throw new InvalidOperationException("Save metadata changed during serialization.");
                }
                writer.Write(world.Tiles.Length);
                // Encode each tile into one little-endian record, byte-identical to
                // BinaryWriter's per-field output, to avoid ~76 stream calls per tile.
                var record = new byte[TileRecordBytes(Magic)];
                foreach (var tile in world.Tiles)
                {
                    int o = 0;
                    PutInt(record, ref o, tile.Plate); PutInt(record, ref o, tile.Downstream); record[o++] = (byte)tile.Environment; record[o++] = (byte)tile.NaturalVegetationPotential; record[o++] = (byte)tile.CurrentVegetation; PutDouble(record, ref o, tile.LastEcologyUpdateDays);
                    record[o++] = (byte)((tile.Continental ? 1 : 0) | (tile.Oasis ? 2 : 0) | (tile.Cultivated ? 4 : 0) | (tile.Fishery ? 8 : 0) | (tile.Irrigated ? 16 : 0));
                    record[o++] = (byte)tile.ElevationLevel; record[o++] = (byte)tile.RidgeMask; record[o++] = (byte)tile.Relief; record[o++] = (byte)tile.WaterBody; record[o++] = (byte)tile.FreshwaterSource;
                    PutFloat(record, ref o, tile.DepressionDepth); PutFloat(record, ref o, tile.OasisInfluence); PutDouble(record, ref o, tile.Saltwater); PutDouble(record, ref o, tile.LandCondition); PutDouble(record, ref o, tile.AquaticCondition);
                    PutFloat(record, ref o, tile.Elevation); PutFloat(record, ref o, tile.Volcanism); PutFloat(record, ref o, tile.Flow); PutDouble(record, ref o, tile.Food); PutDouble(record, ref o, tile.PotentialFood); PutDouble(record, ref o, tile.Freshwater);
                    PutFloat(record, ref o, tile.Cultivation);
                    PutDouble(record, ref o, tile.CultivationCapital); PutInt(record, ref o, tile.CultivationOperator);
                    foreach (var s in tile.Seasons)
                    {
                        PutFloat(record, ref o, s.Temperature); PutFloat(record, ref o, s.Rain); PutFloat(record, ref o, s.Snow); PutFloat(record, ref o, s.WindX); PutFloat(record, ref o, s.Runoff); PutFloat(record, ref o, s.RegionalMoisture); PutFloat(record, ref o, s.Moisture);
                        PutFloat(record, ref o, s.AccessibleFreshwater); PutFloat(record, ref o, s.MaxFood); PutFloat(record, ref o, s.MaxPotentialFood); PutFloat(record, ref o, s.MaxFreshwater); PutFloat(record, ref o, s.MaxSaltwater); PutFloat(record, ref o, s.FoodRecoveryPerDay); PutFloat(record, ref o, s.BiomassRecoveryPerDay); PutFloat(record, ref o, s.WaterRecoveryPerDay); PutFloat(record, ref o, s.Habitat);
                    }
                    if (o != record.Length) throw new InvalidOperationException("Tile record layout does not match its declared size.");
                    writer.Write(record, 0, o);
                }
                writer.Write(world.Resources != null);
                if (world.Resources != null) ResourceCodec.Write(writer, world.Resources);
            }
        }
        public static WorldState Load(byte[] bytes)
        {
            using (var input = new MemoryStream(bytes))
                return Load(input);
        }
        public static WorldState Load(Stream input)
            => LoadCore(input, allowCanonicalNullGeneration: false, out _);

        private static bool IsCurrentTileModel(string magic)
            => magic == Magic || magic == UnifiedMagic || magic == LegacyMagic12 || magic == LegacyMagic13 || magic == LegacyMagic14 || magic == LegacyMagic15;

        private static bool IsBinaryXmlElementStart(byte b) => b >= 0x40 && b <= 0x77;

        private static byte[] ReadExactBytes(BinaryReader reader, int count)
        {
            var data = new byte[count];
            for (int read = 0; read < count;)
            {
                int n = reader.Read(data, read, count - read);
                if (n <= 0) throw new EndOfStreamException("Unable to read beyond the end of the stream.");
                read += n;
            }
            return data;
        }

        private static byte[] SerializeMetadataBytes(WorldState world)
        {
            using (var output = new MemoryStream())
            {
                WriteMetadata(output, world);
                return output.ToArray();
            }
        }

        private static WorldState LoadCore(Stream input, bool allowCanonicalNullGeneration, out string magic)
        {
            using (var zip = new GZipStream(input, CompressionMode.Decompress, true))
            using (var buffered = new BufferedStream(zip, 65536))
            using (var reader = new BinaryReader(buffered))
            {
                magic = reader.ReadString();
                bool currentModel = IsCurrentTileModel(magic);
                if (!currentModel && magic != LegacyMagic10 && magic != LegacyMagic9 && magic != LegacyMagic8)
                    throw new InvalidDataException("Unsupported save format: this opening requires separate regional and local moisture. The older save is preserved.");
                if (allowCanonicalNullGeneration && !currentModel)
                    throw new InvalidDataException("Unsupported canonical fingerprint-save envelope.");

                bool legacyHistory = false, legacySubsistence = false, legacySave15 = false;
                long headerLength;
                Stream metadataSource = buffered;
                if (magic == UnifiedMagic)
                {
                    ushort extensionMask = reader.ReadUInt16();
                    if (extensionMask != UnifiedMaskInt64Metadata)
                        throw new InvalidDataException("Unsupported ANTHROPOCENE-16 extension mask.");
                    headerLength = reader.ReadInt64();
                }
                else if (magic == LegacyMagic12)
                {
                    // Non-seeking 8-byte probe distinguishes b39ce24 Int64 extended saves from
                    // legacy r5 Int32 + Binary XML HistoryMagic saves on non-seekable GZipStream.
                    byte[] probe = ReadExactBytes(reader, 8);
                    long rawInt64 = BinaryPrimitives.ReadInt64LittleEndian(probe);
                    int rawInt32 = BinaryPrimitives.ReadInt32LittleEndian(probe);
                    if (rawInt64 >= 1 && rawInt64 <= MaximumMetadataBytes)
                    {
                        headerLength = rawInt64;
                    }
                    else if (rawInt32 >= 4 && rawInt32 <= MaximumLegacyHeaderBytes && IsBinaryXmlElementStart(probe[4]))
                    {
                        headerLength = rawInt32;
                        metadataSource = new PrefixedReadStream(new[] { probe[4], probe[5], probe[6], probe[7] }, buffered);
                        legacyHistory = true;
                    }
                    else
                    {
                        ValidateMetadataLength(rawInt64);
                        headerLength = rawInt64;
                    }
                }
                else if (magic == LegacyMagic13)
                {
                    legacyHistory = true;
                    headerLength = reader.ReadInt32();
                }
                else if (magic == LegacyMagic14)
                {
                    byte flags = reader.ReadByte();
                    if ((flags & ~3) != 0 || ((flags & 2) != 0 && (flags & 1) == 0))
                        throw new InvalidDataException("Invalid Save14 extension flags.");
                    legacyHistory = (flags & 1) != 0;
                    legacySubsistence = true;
                    headerLength = reader.ReadInt32();
                }
                else if (magic == LegacyMagic15)
                {
                    byte flags = reader.ReadByte();
                    if ((flags & ~7) != 0 || ((flags & 2) != 0 && (flags & 1) == 0))
                        throw new InvalidDataException("Invalid Save15 extension flags.");
                    legacyHistory = (flags & 1) != 0;
                    legacySubsistence = (flags & 4) != 0;
                    legacySave15 = true;
                    headerLength = reader.ReadInt32();
                }
                else
                {
                    headerLength = reader.ReadInt32();
                }

                ValidateMetadataLength(headerLength);
                WorldState world;
                if (allowCanonicalNullGeneration)
                {
                    if (headerLength > MaximumLegacyHeaderBytes)
                        throw new InvalidDataException("Canonical fingerprint header exceeds supported size.");
                    var headerBytes = new byte[headerLength];
                    using (var header = new MetadataReadStream(metadataSource, headerLength))
                    {
                        int offset = 0;
                        while (offset < headerBytes.Length)
                        {
                            int n = header.Read(headerBytes, offset, headerBytes.Length - offset);
                            if (n <= 0) throw new EndOfStreamException("Truncated save metadata.");
                            offset += n;
                        }
                        if (header.Remaining != 0) throw new InvalidDataException("Trailing save metadata.");
                    }
                    using (var xml = XmlDictionaryReader.CreateBinaryReader(headerBytes, XmlDictionaryReaderQuotas.Max))
                    {
                        world = (WorldState)Serializer(typeof(WorldState)).ReadObject(xml);
                        if (xml.MoveToContent() != XmlNodeType.None)
                            throw new InvalidDataException("Trailing save metadata.");
                    }
                    if (world.Generation != null || !SerializeMetadataBytes(world).SequenceEqual(headerBytes))
                        throw new InvalidDataException("Canonical fingerprint header is not the complete canonical serialized header.");
                    world.Generation = new GenerationReport();
                }
                else
                {
                    using (var header = new MetadataReadStream(metadataSource, headerLength))
                    using (var xml = XmlDictionaryReader.CreateBinaryReader(header, XmlDictionaryReaderQuotas.Max))
                    {
                        world = (WorldState)Serializer(typeof(WorldState)).ReadObject(xml);
                        if (xml.MoveToContent() != XmlNodeType.None || header.Remaining != 0)
                            throw new InvalidDataException("Trailing save metadata.");
                    }
                }
                // Generators 8-11 change profiles already stored in this format. Preserve old
                // profiles and generator metadata; aquatic condition uses its original rules
                // for pre-11 saves. No implicit geography or plankton regeneration.
                if (world.Version != 7 || world.Config.Version != 7 || world.Generation == null || world.Generation.GeneratorVersion < 7 || world.Generation.GeneratorVersion > WorldState.GeneratorVersion) throw new InvalidDataException("Unsupported save version; regeneration is never implicit.");
                if (legacySubsistence) world.Config.Neolithic.SubsistenceNeedsCovered = true;
                Ownership.Bind(world);
                MigrateGenerationalDefaults(world);
                NormalizePhysicalContactTimes(world);
                world.Config.MigrateMissingPhysicalFoodHorizons();
                world.Config.Neolithic.MigrateLegacyMaterialReserveDuration(world.Config.TurnDays / world.Config.DaysPerYear);
                if (!currentModel)
                {
                    foreach (var camp in world.Camps)
                    {
                        // Legacy HousingUnits were construction progress at ten per house;
                        // finished Houses each sheltered eight people. Convert once.
                        camp.Inventory.HousingUnits = (camp.Inventory.Houses + camp.Inventory.HousingUnits / 10) * 8 / world.Config.Neolithic.HousingPeoplePerUnit;
                        camp.Inventory.Houses = 0; camp.WaterNeedsMetRatio = 1;
                        camp.StationaryYears = camp.StationaryTurns * world.Config.TurnDays / world.Config.DaysPerYear;
                        // The old automatic-village path could assign agricultural jobs
                        // without Agriculture. Release only those impossible legacy jobs.
                        if (!CultivationEconomy.Enabled(camp)) camp.Workforce.Assignments.RemoveAll(a => a.Role != WorkforceRoles.Gatherer);
                    }
                }
                // HousingUnits was the old carried representation. Transfer it
                // once to the camp's current site after legacy progress conversion;
                // the site list is the sole authority in new saves.
                foreach (var camp in world.Camps.OrderBy(c => c.Id)) NeolithicProduction.MigrateLegacyFixedHousing(world, camp);
                world.Config.Validate();
                SmoothCalendar.RequireCurrentBoundary(world);
                int count = reader.ReadInt32(); if (count != world.Config.Width * world.Config.Height) throw new InvalidDataException("Invalid tile count.");
                world.Tiles = new Tile[count];
                bool hasCultivation = currentModel || magic == LegacyMagic10;
                var record = new byte[TileRecordBytes(magic)];
                for (int i = 0; i < count; i++)
                {
                    ReadRecord(reader, record);
                    int o = 0;
                    var tile = new Tile { Id = i, Plate = GetInt(record, ref o), Downstream = GetInt(record, ref o), Environment = (EnvironmentKind)record[o++], NaturalVegetationPotential = (VegetationTier)record[o++], CurrentVegetation = (VegetationTier)record[o++], LastEcologyUpdateDays = GetDouble(record, ref o) };
                    byte flags = record[o++];
                    tile.Continental = (flags & 1) != 0;
                    tile.Oasis = (flags & 2) != 0;
                    tile.Cultivated = (flags & 4) != 0;
                    tile.Fishery = (flags & 8) != 0;
                    tile.Irrigated = hasCultivation && (flags & 16) != 0;
                    tile.ElevationLevel = record[o++]; tile.RidgeMask = record[o++]; tile.Relief = (Relief)record[o++]; tile.WaterBody = (WaterKind)record[o++]; tile.FreshwaterSource = (FreshwaterSource)record[o++];
                    tile.DepressionDepth = GetFloat(record, ref o); tile.OasisInfluence = GetFloat(record, ref o); tile.Saltwater = GetDouble(record, ref o); tile.LandCondition = GetDouble(record, ref o); tile.AquaticCondition = GetDouble(record, ref o);
                    tile.Elevation = GetFloat(record, ref o); tile.Volcanism = GetFloat(record, ref o); tile.Flow = GetFloat(record, ref o); tile.Food = GetDouble(record, ref o); tile.PotentialFood = GetDouble(record, ref o); tile.Freshwater = GetDouble(record, ref o);
                    tile.Cultivation = hasCultivation ? GetFloat(record, ref o) : 0;
                    tile.CultivationCapital = currentModel ? GetDouble(record, ref o) : Math.Pow(tile.Cultivation / world.Config.ReferenceIntensity, 2);
                    tile.CultivationOperator = currentModel ? GetInt(record, ref o) : -1;
                    for (int s = 0; s < 4; s++) tile.Seasons[s] = new SeasonData
                    {
                        Temperature = GetFloat(record, ref o), Rain = GetFloat(record, ref o), Snow = GetFloat(record, ref o), WindX = GetFloat(record, ref o), Runoff = GetFloat(record, ref o), RegionalMoisture = GetFloat(record, ref o), Moisture = GetFloat(record, ref o),
                        AccessibleFreshwater = GetFloat(record, ref o), MaxFood = GetFloat(record, ref o), MaxPotentialFood = GetFloat(record, ref o), MaxFreshwater = GetFloat(record, ref o), MaxSaltwater = GetFloat(record, ref o), FoodRecoveryPerDay = GetFloat(record, ref o), BiomassRecoveryPerDay = GetFloat(record, ref o), WaterRecoveryPerDay = GetFloat(record, ref o), Habitat = GetFloat(record, ref o)
                    };
                    world.Tiles[i] = tile;
                }
                world.Resources = currentModel || magic == LegacyMagic10 ? (reader.ReadBoolean() ? ResourceCodec.Read(reader, count) : null) : (magic == LegacyMagic9 ? ResourceCodec.Read(reader, count) : null);
                if (legacyHistory)
                {
                    // Legacy r5 v12-v15 trailing AutonomousElderHistorySave block (v3-v5 receipts retired).
                    // Validate length and consume exact bytes so any Save14/Save15 tail aligns cleanly.
                    int extLength = reader.ReadInt32();
                    if (extLength < 1 || extLength > 16 * 1024 * 1024)
                        throw new InvalidDataException("Invalid autonomous history extension length.");
                    ReadExactBytes(reader, extLength);
                }
                if (legacySubsistence)
                {
                    if (reader.ReadInt32() != world.Camps.Count) throw new InvalidDataException("Invalid Save14 camp count.");
                    foreach (var camp in world.Camps.OrderBy(c => c.Id))
                    {
                        if (reader.ReadInt32() != camp.Id) throw new InvalidDataException("Invalid Save14 camp identity.");
                        if (!reader.ReadBoolean()) continue;
                        double value = reader.ReadDouble();
                        if (double.IsNaN(value) || double.IsInfinity(value) || value < 0 || value > 1)
                            throw new InvalidDataException("Invalid Save14 physical clothing coverage.");
                        camp.PhysicalClothingPerCapita = value;
                    }
                }
                if (legacySave15)
                {
                    byte rules = reader.ReadByte();
                    if ((rules & ~3) != 0 || rules == 0) throw new InvalidDataException("Invalid Save15 rule flags.");
                    world.Config.SettlingGraceOnce = (rules & 1) != 0; world.Config.PlantTentsEnabled = (rules & 2) != 0;
                    double clothPerTent = reader.ReadDouble();
                    if (double.IsNaN(clothPerTent) || double.IsInfinity(clothPerTent) || clothPerTent < 0)
                        throw new InvalidDataException("Invalid Save15 cloth per tent.");
                    world.Config.Neolithic.ClothPerLightHousing = clothPerTent;
                    if (reader.ReadInt32() != world.Camps.Count) throw new InvalidDataException("Invalid Save15 camp count.");
                    foreach (var camp in world.Camps.OrderBy(c => c.Id))
                    {
                        if (reader.ReadInt32() != camp.Id) throw new InvalidDataException("Invalid Save15 camp identity.");
                        camp.SettledExpectationEstablished = reader.ReadBoolean();
                        camp.SettlingYears = reader.ReadDouble(); camp.SiteYears = reader.ReadDouble();
                        if (double.IsNaN(camp.SettlingYears) || double.IsInfinity(camp.SettlingYears) || camp.SettlingYears < 0 ||
                            double.IsNaN(camp.SiteYears) || double.IsInfinity(camp.SiteYears) || camp.SiteYears < 0)
                            throw new InvalidDataException("Invalid Save15 settling tenure.");
                    }
                }
                if (allowCanonicalNullGeneration && buffered.ReadByte() != -1)
                    throw new InvalidDataException("Trailing bytes after canonical fingerprint payload.");
                ValidateCampExtensionFields(world);
                NeolithicProduction.NormalizeFixedHousing(world);
                IrrigationEconomy.Validate(world);
                FisheryState.Normalize(world);
                foreach (var edge in world.Rivers)
                {
                    if (world.Tiles[edge.TileA].RiverEdges == null) world.Tiles[edge.TileA].RiverEdges = Enumerable.Repeat(-1, 6).ToArray();
                    world.Tiles[edge.TileA].RiverEdges[edge.SideA] = edge.Id;
                    if (edge.TileB < 0) continue;
                    if (world.Tiles[edge.TileB].RiverEdges == null) world.Tiles[edge.TileB].RiverEdges = Enumerable.Repeat(-1, 6).ToArray();
                    world.Tiles[edge.TileB].RiverEdges[edge.SideB] = edge.Id;
                }
                foreach (var turn in world.History) { turn.Pressure = new System.Collections.Generic.List<PressureEntry>(); turn.EcologyBalances = new System.Collections.Generic.List<EcologyBalance>(); turn.Production = turn.Production ?? new System.Collections.Generic.List<ProductionReceipt>(); turn.MaterialTransfers = turn.MaterialTransfers ?? new System.Collections.Generic.List<MaterialReceipt>(); }
                TurnResolver.Invariants(world); ElevationLevelStage.Validate(world); BoundaryRiverStage.Validate(world); ResourceValidation.Validate(world);
                if (world.Resources != null) MaterialAccessIndex.For(world);
                return world;
            }
        }
        // Fixed tile record: 109 bytes of tile fields plus four 16-float season profiles.
        // Envelopes 8/9 lack Cultivation; envelope 10 lacks capital and operator.
        private static int TileRecordBytes(string magic)
        {
            bool current = IsCurrentTileModel(magic);
            return 93 + 4 * 16 * 4 + (current || magic == LegacyMagic10 ? 4 : 0) + (current ? 12 : 0);
        }
        private static void WriteMetadata(Stream stream, WorldState metadata)
        {
            using (var xml = XmlDictionaryWriter.CreateBinaryWriter(stream, null, null, false)) Serializer(typeof(WorldState)).WriteObject(xml, metadata);
        }
        internal static void ValidateMetadataLength(long length)
        {
            if (length < 1 || length > MaximumMetadataBytes) throw new InvalidDataException("Invalid save metadata size (supported range: 1 byte to 8 GiB).");
        }
        internal static void WriteMetadataPrefix(BinaryWriter writer, long length, bool forceUnified = false)
        {
            ValidateMetadataLength(length);
            if (!forceUnified && length <= int.MaxValue)
            {
                writer.Write(Magic);
                writer.Write((int)length);
            }
            else
            {
                writer.Write(UnifiedMagic);
                writer.Write(UnifiedMaskInt64Metadata);
                writer.Write(length);
            }
        }
        // Lightweight non-seeking stream prefix for legacy ANTHROPOCENE-12 dispatch on GZipStream.
        // Never owns or disposes the tail stream.
        internal sealed class PrefixedReadStream : Stream
        {
            private readonly byte[] prefix;
            private readonly Stream tail;
            private int position;
            internal PrefixedReadStream(byte[] prefix, Stream tail)
            {
                this.prefix = prefix ?? throw new ArgumentNullException(nameof(prefix));
                this.tail = tail ?? throw new ArgumentNullException(nameof(tail));
            }
            public override int Read(byte[] buffer, int offset, int count)
            {
                if (count <= 0) return 0;
                if (position < prefix.Length)
                {
                    int copy = Math.Min(count, prefix.Length - position);
                    Buffer.BlockCopy(prefix, position, buffer, offset, copy);
                    position += copy;
                    return copy;
                }
                return tail.Read(buffer, offset, count);
            }
            public override bool CanRead => true;
            public override bool CanSeek => false;
            public override bool CanWrite => false;
            public override long Length => throw new NotSupportedException();
            public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
            public override void Flush() { }
            public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
            public override void SetLength(long value) => throw new NotSupportedException();
            public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        }
        // These wrappers never own their underlying stream. All counters are
        // Int64; neither path allocates from an untrusted declared length.
        internal sealed class MetadataWriteStream : Stream
        {
            private readonly Stream destination;
            private readonly long limit;
            private long written;
            internal MetadataWriteStream(Stream destination, long limit) { this.destination = destination; this.limit = limit; }
            public override void Write(byte[] buffer, int offset, int count)
            {
                if (count < 0 || count > limit - written) throw new InvalidDataException("Save metadata exceeds its supported or measured size.");
                destination?.Write(buffer, offset, count); written += count;
            }
            public override void WriteByte(byte value)
            {
                if (written >= limit) throw new InvalidDataException("Save metadata exceeds its supported or measured size.");
                destination?.WriteByte(value); written++;
            }
            public override void Flush() { }
            public override bool CanRead => false;
            public override bool CanSeek => false;
            public override bool CanWrite => true;
            public override long Length => written;
            public override long Position { get => written; set => throw new NotSupportedException(); }
            public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
            public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
            public override void SetLength(long value) => throw new NotSupportedException();
        }
        internal sealed class MetadataReadStream : Stream
        {
            private readonly Stream source;
            internal long Remaining { get; private set; }
            internal MetadataReadStream(Stream source, long length) { this.source = source; Remaining = length; }
            public override int Read(byte[] buffer, int offset, int count)
            {
                int wanted = (int)Math.Min(Remaining, count);
                if (wanted == 0) return 0;
                int read = source.Read(buffer, offset, wanted);
                if (read == 0) throw new EndOfStreamException("Truncated save metadata.");
                Remaining -= read; return read;
            }
            public override bool CanRead => true;
            public override bool CanSeek => false;
            public override bool CanWrite => false;
            public override long Length => throw new NotSupportedException();
            public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
            public override void Flush() { }
            public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
            public override void SetLength(long value) => throw new NotSupportedException();
            public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        }
        private static void ReadRecord(BinaryReader reader, byte[] record)
        {
            for (int read = 0; read < record.Length;)
            {
                int n = reader.Read(record, read, record.Length - read);
                if (n <= 0) throw new EndOfStreamException("Unable to read beyond the end of the stream.");
                read += n;
            }
        }
        private static void PutInt(byte[] b, ref int o, int value) { BinaryPrimitives.WriteInt32LittleEndian(new Span<byte>(b, o, 4), value); o += 4; }
        private static void PutFloat(byte[] b, ref int o, float value) => PutInt(b, ref o, BitConverter.SingleToInt32Bits(value));
        private static void PutDouble(byte[] b, ref int o, double value) { BinaryPrimitives.WriteInt64LittleEndian(new Span<byte>(b, o, 8), BitConverter.DoubleToInt64Bits(value)); o += 8; }
        private static int GetInt(byte[] b, ref int o) { int value = BinaryPrimitives.ReadInt32LittleEndian(new ReadOnlySpan<byte>(b, o, 4)); o += 4; return value; }
        private static float GetFloat(byte[] b, ref int o) => BitConverter.Int32BitsToSingle(GetInt(b, ref o));
        private static double GetDouble(byte[] b, ref int o) { double value = BitConverter.Int64BitsToDouble(BinaryPrimitives.ReadInt64LittleEndian(new ReadOnlySpan<byte>(b, o, 8))); o += 8; return value; }
        private static void NormalizePhysicalContactTimes(WorldState world)
        {
            foreach (var society in world.Societies ?? new System.Collections.Generic.List<Society>())
                foreach (var contact in society.Memory?.Contacts ?? new System.Collections.Generic.List<SettlementContact>())
                {
                    if (double.IsNaN(contact.ObservedDays))
                        contact.ObservedDays = Math.Min(world.Days, Math.Max(0, contact.Turn) * world.Config.TurnDays);
                    if (double.IsInfinity(contact.ObservedDays) || contact.ObservedDays < 0 || contact.ObservedDays > world.Days + 1e-8)
                        throw new InvalidDataException("Invalid physical contact timestamp.");
                }
        }
        private static void MigrateGenerationalDefaults(WorldState world)
        {
            var config = world.Config;
            world.MaterialSources = world.MaterialSources ?? new System.Collections.Generic.List<MaterialSourceState>();
            world.MaterialKnowledge = world.MaterialKnowledge ?? new System.Collections.Generic.List<MaterialKnowledge>();
            KilnEconomy.Validate(world); WeirEconomy.Validate(world);PastureEconomy.Validate(world);LivestockEconomy.Validate(world);ExpeditionEconomy.Validate(world);
            world.FisherySites = world.FisherySites ?? new System.Collections.Generic.List<FisherySite>();
            world.DemographicMigrations = world.DemographicMigrations ?? new System.Collections.Generic.List<DemographicMigrationRecord>();
            foreach (var camp in world.Camps)
            {
                if (camp.Inventory == null) camp.Inventory = new CampInventory();
                if (camp.Workforce == null) camp.Workforce = new PopulationLedger();
                if (camp.CraftingPriorities == null) camp.CraftingPriorities = new CraftingPriorities();
                camp.LastSelectedFishingGrounds = camp.LastSelectedFishingGrounds ?? new System.Collections.Generic.List<int>();
            }
            foreach (var soc in world.Societies)
            {
                if (!soc.OpeningTransitionProcessedInitialized)
                {
                    // Completed legacy openings cannot replay rewards even if an
                    // older save has no transition seed or compatibility grant.
                    soc.OpeningTransitionProcessed = soc.Progression.Era != Era.Paleolithic || soc.Technology != Technology.None || soc.TransitionSeeds != null && soc.TransitionSeeds.Count > 0;
                    soc.OpeningTransitionProcessedInitialized = true;
                }
                if (soc.Progression.Era == Era.Neolithic && soc.Technology != Technology.None)
                    soc.Technologies[(int)soc.Technology] = true;
                if (soc.NeolithicExperience == null || soc.NeolithicExperience.Length != 3) soc.NeolithicExperience = new double[3];
                if (soc.CraftExperience == null) soc.CraftExperience = new System.Collections.Generic.Dictionary<string, double>();
                if (soc.UnlockedSpecialists == null) soc.UnlockedSpecialists = new System.Collections.Generic.List<string>();
                if (soc.NeolithicTechnologies == null) soc.NeolithicTechnologies = new System.Collections.Generic.List<string>();
                if (soc.CivicExperience == null) soc.CivicExperience = new System.Collections.Generic.Dictionary<string, double>();
                if (soc.CivicPrecedents == null) soc.CivicPrecedents = new System.Collections.Generic.List<string>();
                CivicGovernance.ValidateLoadedSociety(soc);
                soc.FishingGroundKnowledge = soc.FishingGroundKnowledge ?? new System.Collections.Generic.List<FishingGroundSnapshot>();
                soc.SurveyMemory = soc.SurveyMemory ?? new System.Collections.Generic.List<TileSurveySnapshot>();
            }
            bool legacyGenerationalConfig = config.StartingReserveGenerations <= 0 && config.HunterCarryGenerations <= 0 && config.MinimumStorageGenerations <= 0 && config.MaximumStorageGenerations <= 0;
            if (config.StartingReserveGenerations <= 0) config.StartingReserveGenerations = 1;
            if (config.HunterCarryGenerations <= 0) config.HunterCarryGenerations = 2.5;
            if (config.MinimumStorageGenerations <= 0) config.MinimumStorageGenerations = 1;
            if (config.MaximumStorageGenerations < config.MinimumStorageGenerations) config.MaximumStorageGenerations = 4;
            if (config.HuntBreedingReserveFraction <= 0) config.HuntBreedingReserveFraction = .2;
            if (config.SustainableHuntPopulation <= 0) config.SustainableHuntPopulation = 16;
            if (config.SustainableHerdGrowthRetention <= 0) config.SustainableHerdGrowthRetention = .25;
            if (!config.ManagedHerdDefaultsInitialized)
            {
                if (config.AnimalsPerHerder <= 0 || double.IsNaN(config.AnimalsPerHerder) || double.IsInfinity(config.AnimalsPerHerder)) config.AnimalsPerHerder = 2;
                if (config.AnimalFoodPerManagedAnimal <= 0 || double.IsNaN(config.AnimalFoodPerManagedAnimal) || double.IsInfinity(config.AnimalFoodPerManagedAnimal)) config.AnimalFoodPerManagedAnimal = 1;
                if (config.AnimalFoodNutritionExponent <= 0 || double.IsNaN(config.AnimalFoodNutritionExponent) || double.IsInfinity(config.AnimalFoodNutritionExponent)) config.AnimalFoodNutritionExponent = 1;
                if (config.AnimalManagementExponent <= 0 || double.IsNaN(config.AnimalManagementExponent) || double.IsInfinity(config.AnimalManagementExponent)) config.AnimalManagementExponent = 1;
                config.ManagedHerdDefaultsInitialized = true;
            }
            world.History ??= new System.Collections.Generic.List<TurnRecord>();
            foreach (var turn in world.History) { turn.ManagedHerds ??= new System.Collections.Generic.List<ManagedHerdReport>(); turn.Fissions ??= new System.Collections.Generic.List<FissionReport>(); turn.Migrations ??= new System.Collections.Generic.List<MigrationReport>(); turn.Trades ??= new System.Collections.Generic.List<TradeRecord>(); turn.SettlementWelfare ??= new System.Collections.Generic.List<SettlementWelfareReport>(); turn.LineageWelfare ??= new System.Collections.Generic.List<LineageWelfareReport>(); }
            foreach (var herd in world.Herds)
                if (!herd.NutritionInitialized) { herd.LastNutrition = herd.LastFoodNutrition = herd.LastWaterNutrition = herd.ManagementFulfillment = 1; herd.NutritionInitialized = true; }
            foreach (var camp in world.Camps)
            {
                if (!camp.ManagedBreedingPolicyInitialized)
                    camp.ManagedBreedingIntensity = .55;
                else if (double.IsNaN(camp.ManagedBreedingIntensity) || double.IsInfinity(camp.ManagedBreedingIntensity) || camp.ManagedBreedingIntensity < 0 || camp.ManagedBreedingIntensity > 1)
                    throw new InvalidDataException("Invalid managed breeding intensity.");
                camp.ManagedBreedingPolicyInitialized = true;
                // Herd target (Docs/HerdLabour.md): absent in older saves, which load unset and so never slaughter.
                if (!camp.HerdTargetSet) camp.HerdTarget = 0;
                else if (camp.HerdTarget < 0) throw new InvalidDataException("Invalid herd target.");
                CivicGovernance.ValidateLoadedCamp(camp);
            }
            if (config.ActiveFishingPracticeMultiplier <= 0) config.ActiveFishingPracticeMultiplier = 4.25;
            if (config.GrasslandHerdDensityMultiplier <= 0) config.GrasslandHerdDensityMultiplier = 1.35;
            if (config.SteppeHerdDensityMultiplier <= 0) config.SteppeHerdDensityMultiplier = 1.15;
            if (legacyGenerationalConfig)
            {
                config.HunterForagePerPerson = 1;
                foreach (var species in config.Species.Where(s => s.MaximumHerdSize == 32))
                    species.MaximumHerdSize = species.Id == "antelope" || species.Id == "bison" ? 150 : species.Id == "horse" ? 120 : species.Id == "goat" ? 90 : species.Id == "camel" ? 80 : 120;
                foreach (var herd in world.Herds.Where(h => h.DomesticCamp < 0 && h.Capacity == 32)) herd.Capacity = config.GetSpecies(herd.Species).MaximumHerdSize;
            }
        }
        private static WorldState CopyWithoutTiles(WorldState w, bool canonicalizeSocieties = false) => new WorldState { PastureAgreements=w.PastureAgreements?.OrderBy(a=>a.Id).ToList(), NextPastureAgreement=w.NextPastureAgreement, Weirs = w.Weirs?.OrderBy(p => p.Key).ToDictionary(p => p.Key, p => p.Value), Kilns = w.Kilns?.OrderBy(p => p.Key).ToDictionary(p => p.Key, p => p.Value), SubsistenceClaims = w.SubsistenceClaims?.OrderBy(c => c.Tile).ThenBy(c => c.Resource).ToList(), Canals = w.Canals?.OrderBy(s => s.Id).ToList(), IrrigatedFields = w.IrrigatedFields?.OrderBy(f => f.Tile).ToList(), MaterialSources = w.MaterialSources, MaterialKnowledge = w.MaterialKnowledge?.OrderBy(k => k == null ? int.MinValue : k.Society).ThenBy(k => k == null ? int.MinValue : k.Tile).ThenBy(k => k == null ? null : k.Source, StringComparer.Ordinal).ThenBy(k => k == null ? -1 : (int)k.Material).ThenBy(k => k == null ? double.NegativeInfinity : k.SurveyedDays).ThenBy(k => k == null ? double.NegativeInfinity : k.DiscoveredDays).ThenBy(k => k == null ? int.MinValue : k.ObservedBand).ToList(), FixedHousing = w.FixedHousing?.OrderBy(s => s.CampId).ThenBy(s => s.Tile).ToList(), FisherySites = w.FisherySites?.OrderBy(s => s.TileId).ToList(), DemographicMigrations = w.DemographicMigrations, Version = w.Version, Seed = w.Seed, Turn = w.Turn, NextId = w.NextId, PlayerCount = w.PlayerCount, Days = w.Days, Config = w.Config, Camps = w.Camps, Societies = canonicalizeSocieties ? w.Societies?.Select(s => s?.WithSortedSurveyMemory()).ToList() : w.Societies, Improvements = w.Improvements, Hunters = w.Hunters, Herds = w.Herds, Rivers = w.Rivers, History = w.History, Generation = w.Generation, Tiles = null };
        private static WorldState CanonicalForFingerprint(WorldState w)
        {
            FisheryState.Normalize(w);
            NormalizePhysicalContactTimes(w);
            ValidateCampExtensionFields(w);
            var copy = new WorldState
            {
                PastureAgreements = w.PastureAgreements?.OrderBy(a => a.Id).ToList(),
                NextPastureAgreement = w.NextPastureAgreement,
                Weirs = w.Weirs?.OrderBy(p => p.Key).ToDictionary(p => p.Key, p => p.Value),
                Kilns = w.Kilns?.OrderBy(p => p.Key).ToDictionary(p => p.Key, p => p.Value),
                SubsistenceClaims = w.SubsistenceClaims?.OrderBy(c => c.Tile).ThenBy(c => c.Resource).ToList(),
                Canals = w.Canals?.OrderBy(s => s.Id).ToList(),
                IrrigatedFields = w.IrrigatedFields?.OrderBy(f => f.Tile).ToList(),
                MaterialSources = w.MaterialSources,
                MaterialKnowledge = w.MaterialKnowledge,
                FixedHousing = w.FixedHousing?.OrderBy(s => s.CampId).ThenBy(s => s.Tile).ToList(),
                FisherySites = w.FisherySites?.OrderBy(s => s.TileId).ToList(),
                DemographicMigrations = w.DemographicMigrations,
                Version = w.Version,
                Seed = w.Seed,
                Turn = w.Turn,
                NextId = w.NextId,
                PlayerCount = w.PlayerCount,
                Days = w.Days,
                Config = w.Config,
                Tiles = w.Tiles,
                Camps = w.Camps.OrderBy(c => c.Id).ToList(),
                Societies = w.Societies.OrderBy(s => s.Id).ToList(),
                Improvements = w.Improvements.OrderBy(i => i.Id).ToList(),
                Hunters = w.Hunters.OrderBy(h => h.Id).ToList(),
                Herds = w.Herds.OrderBy(h => h.Id).ToList(),
                Rivers = w.Rivers,
                History = w.History,
                Generation = null,
                Resources = w.Resources
            };
            RequireBoundOwnership(copy);
            return copy;
        }
        public static string ConfigurationHash(SimulationConfig config)
        {
            using (var output = new MemoryStream())
            {
                using (var writer = XmlDictionaryWriter.CreateBinaryWriter(output, null, null, false)) Serializer(typeof(SimulationConfig)).WriteObject(writer, config);
                using (var hash = SHA256.Create()) return BitConverter.ToString(hash.ComputeHash(output.ToArray())).Replace("-", "");
            }
        }
        public static string Fingerprint(WorldState w)
        {
            // Exclude wall-clock generation timings and memory warnings from authoritative state hashing.
            var copy = CanonicalForFingerprint(w);
            using (var hash = SHA256.Create())
            {
                using (var hashing = new CryptoStream(Stream.Null, hash, CryptoStreamMode.Write)) WritePayload(hashing, copy);
                return BitConverter.ToString(hash.Hash).Replace("-", "");
            }
        }
        public static string PayloadFingerprint(byte[] snapshot)
        {
            using (var input = new MemoryStream(snapshot))
            using (var zip = new GZipStream(input, CompressionMode.Decompress))
            using (var hash = SHA256.Create())
                return BitConverter.ToString(hash.ComputeHash(zip)).Replace("-", "");
        }
        // Single authoritative export for bridge canonical fingerprint snapshots (eliminating duplicate WorldState field copies).
        public static byte[] SaveCanonicalFingerprintPayload(WorldState world)
        {
            var copy = CanonicalForFingerprint(world);
            using (var output = new MemoryStream())
            {
                using (var zip = new GZipStream(output, CompressionLevel.Fastest, true)) WritePayload(zip, copy);
                return output.ToArray();
            }
        }
        // Validates and loads a canonical fingerprint snapshot (v11..v16), verifying Generation==null,
        // canonical XML header equality, zero trailing bytes, full uncompressed payload SHA-256 parity
        // on current envelopes, and optional expectedFingerprint match.
        public static WorldState ValidateCanonicalFingerprintPayload(byte[] snapshot, string expectedFingerprint = null)
        {
            if (snapshot == null || snapshot.Length == 0)
                throw new InvalidDataException("Empty canonical fingerprint snapshot.");
            using (var input = new MemoryStream(snapshot))
            {
                var world = LoadCore(input, allowCanonicalNullGeneration: true, out string magic);
                string payloadFp = (magic == Magic || magic == UnifiedMagic || expectedFingerprint != null) ? PayloadFingerprint(snapshot) : null;
                string worldFp = (magic == Magic || magic == UnifiedMagic || expectedFingerprint != null) ? Fingerprint(world) : null;
                if ((magic == Magic || magic == UnifiedMagic) && payloadFp != worldFp)
                    throw new InvalidDataException("Canonical fingerprint payload hash does not match validated WorldState.");
                if (expectedFingerprint != null &&
                    (!string.Equals(payloadFp, expectedFingerprint, StringComparison.OrdinalIgnoreCase) ||
                     !string.Equals(worldFp, expectedFingerprint, StringComparison.OrdinalIgnoreCase)))
                    throw new InvalidDataException("Canonical fingerprint snapshot does not match expected fingerprint.");
                return world;
            }
        }
        // Compare pre-overlay authoritative fields without mutating the original world.
        public static string LegacyFingerprint(WorldState w)
        {
            var copy = CopyWithoutTiles(w); copy.Tiles = w.Tiles; return Fingerprint(copy);
        }
    }
}
