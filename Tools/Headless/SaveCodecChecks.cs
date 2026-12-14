using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Runtime.Serialization;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using Anthropocene.Simulation;

internal static class SaveCodecChecks
{
    private static int checks;
    private static void Check(bool ok, string message) { checks++; if (!ok) throw new Exception("Save codec: " + message); }
    private static void Reject(Action action, string message)
    {
        bool rejected = false;
        try { action(); }
        catch (InvalidDataException) { rejected = true; }
        catch (EndOfStreamException) { rejected = true; }
        catch (SerializationException) { rejected = true; }
        catch (XmlException) { rejected = true; }
        Check(rejected, message);
    }
    private static byte[] Unzip(byte[] bytes)
    {
        using var source = new MemoryStream(bytes); using var zip = new GZipStream(source, CompressionMode.Decompress);
        using var result = new MemoryStream(); zip.CopyTo(result); return result.ToArray();
    }
    private static byte[] Zip(byte[] bytes)
    {
        using var result = new MemoryStream();
        using (var zip = new GZipStream(result, CompressionLevel.Fastest, true)) zip.Write(bytes, 0, bytes.Length);
        return result.ToArray();
    }
    private static byte[] Reframe(byte[] payload, string envelope, long delta = 0, bool truncate = false)
    {
        using var input = new MemoryStream(payload); using var reader = new BinaryReader(input);
        reader.ReadString(); int size = reader.ReadInt32(); byte[] rest = reader.ReadBytes((int)(input.Length - input.Position));
        using var result = new MemoryStream(); using var writer = new BinaryWriter(result);
        writer.Write(envelope);
        if (envelope == "ANTHROPOCENE-16") { writer.Write(SaveCodec.UnifiedMaskInt64Metadata); writer.Write(size + delta); }
        else if (envelope == "ANTHROPOCENE-12") writer.Write(size + delta);
        else writer.Write(checked(size + (int)delta));
        writer.Write(rest, 0, truncate ? size / 2 : rest.Length); writer.Flush(); return Zip(result.ToArray());
    }
    private static byte[] BuildLegacyR5Envelope(byte[] v11Payload, string envelope, byte? extFlags, byte[] historyTail,
        Action<BinaryWriter> extraTail = null)
    {
        using var input = new MemoryStream(v11Payload); using var reader = new BinaryReader(input);
        reader.ReadString();
        int size = reader.ReadInt32();
        byte[] rest = reader.ReadBytes((int)(input.Length - input.Position));
        using var result = new MemoryStream(); using var writer = new BinaryWriter(result);
        writer.Write(envelope);
        if (extFlags.HasValue) writer.Write(extFlags.Value);
        writer.Write(size);
        writer.Write(rest);
        if (historyTail != null) { writer.Write(historyTail.Length); writer.Write(historyTail); }
        extraTail?.Invoke(writer);
        writer.Flush();
        return Zip(result.ToArray());
    }
    private sealed class FragmentedStream : Stream
    {
        private readonly MemoryStream data;
        internal bool Closed;
        internal FragmentedStream(byte[] bytes) { data = new MemoryStream(bytes); }
        public override int Read(byte[] buffer, int offset, int count) => data.Read(buffer, offset, Math.Min(7, count));
        public override bool CanRead => !Closed;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        public override void Flush() { }
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        protected override void Dispose(bool disposing) { Closed = true; if (disposing) data.Dispose(); base.Dispose(disposing); }
    }
    public static int Run()
    {
        checks = 0;
        var w = AgriculturalTechnologyChecks.Fixture(); var c = w.Camps[0];
        int tileCount = w.Tiles.Length;
        w.Resources = new WorldResourceState { MaximumQuantity = 100000, CatalogHash = ResourceCatalog.Hash,
            ProfileHash = ResourceCatalog.Hash, ConfigurationHash = ResourceCatalog.Hash,
            Provinces = Array.Empty<GeologicalProvince>(), Province = new ushort[tileCount], History = new ushort[tileCount],
            Host = new byte[tileCount], Marine = new byte[tileCount], Stone = new ushort[tileCount], Clay = new ushort[tileCount],
            Wood = new ushort[tileCount], WoodRecoveryPerYear = .05 };
        w.Resources.Stone[c.Tile] = 123;
        c.StationaryYears = 77; c.Inventory.HousingUnits = 0;
        NeolithicProduction.AddFixedHousing(w, c, 7, w.Days);
        var tile = w.Tiles[c.Tile]; tile.CultivationCapital = .4; tile.CultivationOperator = c.Id;
        byte[] saved = SaveCodec.Save(w), payload = Unzip(saved); string expected = SaveCodec.Fingerprint(w);
        using (var reader = new BinaryReader(new MemoryStream(payload))) Check(reader.ReadString() == "ANTHROPOCENE-11", "ordinary saves retain envelope 11 when opt-in v16 flags are off");
        using (var output = new MemoryStream())
        {
            SaveCodec.Save(w, output);
            Check(output.CanWrite, "saving leaves the caller's stream open");
            Check(Unzip(output.ToArray()).SequenceEqual(payload), "byte-array and streaming save payloads agree");
            output.Position = 0; var restored = SaveCodec.Load(output);
            Check(output.CanRead, "loading leaves the caller's stream open");
            Check(SaveCodec.Fingerprint(restored) == expected, "streaming roundtrip preserves all authoritative fields");
        }
        foreach (string format in new[] { "ANTHROPOCENE-11", "ANTHROPOCENE-12", "ANTHROPOCENE-16" })
        {
            byte[] framed = Reframe(payload, format);
            using var fragmented = new FragmentedStream(framed);
            var loaded = SaveCodec.Load(fragmented);
            Check(loaded.Resources != null && loaded.Resources.Stone[c.Tile] == 123, format + " preserves the separate resource block");
            Check(!fragmented.Closed, format + " does not close a non-seekable source");
            Check(SaveCodec.Fingerprint(loaded) == expected, format + " fragmented load preserves state without legacy migrations");
            Check(loaded.Camps[0].StationaryYears == 77, format + " retains physical stationary time");
            Check(loaded.Tiles[c.Tile].CultivationCapital == .4 && loaded.Tiles[c.Tile].CultivationOperator == c.Id, format + " retains capital/operator layout");
            var reference = SaveCodec.Load(saved);
            new TurnResolver().Resolve(reference, new Dictionary<int, List<Order>>());
            new TurnResolver().Resolve(loaded, new Dictionary<int, List<Order>>());
            Check(SaveCodec.Fingerprint(reference) == SaveCodec.Fingerprint(loaded), format + " exact next-turn continuation");
            Reject(() => SaveCodec.Load(Reframe(payload, format, -1)), format + " rejects undersized metadata");
            Reject(() => SaveCodec.Load(Reframe(payload, format, 1)), format + " cannot consume tile bytes as metadata");
            Reject(() => SaveCodec.Load(Reframe(payload, format, truncate: true)), format + " rejects truncated metadata");
        }
        foreach (long size in new[] { 1L, 512L * 1024 * 1024 + 1, int.MaxValue, (long)int.MaxValue + 1, SaveCodec.MaximumMetadataBytes })
        {
            using var buffer = new MemoryStream(); using var writer = new BinaryWriter(buffer);
            SaveCodec.WriteMetadataPrefix(writer, size); writer.Flush(); buffer.Position = 0;
            using var reader = new BinaryReader(buffer);
            string magic = reader.ReadString();
            Check(magic == (size <= int.MaxValue ? "ANTHROPOCENE-11" : "ANTHROPOCENE-16"), "length chooses compatible envelope at " + size);
            if (magic == "ANTHROPOCENE-16") Check(reader.ReadUInt16() == SaveCodec.UnifiedMaskInt64Metadata, "v16 prefix sets Int64 metadata mask at " + size);
            Check((magic == "ANTHROPOCENE-11" ? reader.ReadInt32() : reader.ReadInt64()) == size, "length survives prefix at " + size);
            SaveCodec.ValidateMetadataLength(size);
        }
        foreach (long size in new[] { -1L, 0, SaveCodec.MaximumMetadataBytes + 1, long.MaxValue })
        {
            using var buffer = new MemoryStream(); using var writer = new BinaryWriter(buffer);
            Reject(() => SaveCodec.WriteMetadataPrefix(writer, size), "writer rejects unsupported length " + size);
            Check(buffer.Length == 0, "invalid metadata length writes no prefix");
            writer.Write("ANTHROPOCENE-12"); writer.Write(size); writer.Flush();
            using var input = new MemoryStream(Zip(buffer.ToArray()));
            Reject(() => SaveCodec.Load(input), "legacy v12 loader rejects unsupported length before allocation " + size);
            Check(input.CanRead, "failed load leaves its input open");

            using var v16Buf = new MemoryStream(); using var v16Writer = new BinaryWriter(v16Buf);
            v16Writer.Write("ANTHROPOCENE-16"); v16Writer.Write(SaveCodec.UnifiedMaskInt64Metadata); v16Writer.Write(size); v16Writer.Flush();
            using var v16Input = new MemoryStream(Zip(v16Buf.ToArray()));
            Reject(() => SaveCodec.Load(v16Input), "v16 loader rejects unsupported length before allocation " + size);
        }
        foreach (ushort badMask in new ushort[] { 0, 2, 3, ushort.MaxValue })
        {
            using var badBuf = new MemoryStream(); using var bw = new BinaryWriter(badBuf);
            bw.Write("ANTHROPOCENE-16"); bw.Write(badMask); bw.Write(100L); bw.Flush();
            Reject(() => SaveCodec.Load(Zip(badBuf.ToArray())), "v16 rejects unknown extension mask " + badMask);
        }
        byte[] block = new byte[1024 * 1024];
        using (var count = new SaveCodec.MetadataWriteStream(null, (long)int.MaxValue + 1))
        {
            for (int i = 0; i < 2048; i++) count.Write(block, 0, block.Length);
            Check(count.Length == (long)int.MaxValue + 1, "counting exceeds Int32 without a metadata-sized buffer");
            Reject(() => count.WriteByte(1), "writer enforces its measured limit before emitting an extra byte");
        }
        using (var source = new MemoryStream(new byte[] { 1, 2, 3, 99 }))
        {
            using (var bounded = new SaveCodec.MetadataReadStream(source, 3))
            {
                Check(bounded.Read(block, 0, block.Length) == 3, "reader stops at the declared metadata boundary");
                Check(bounded.Read(block, 0, block.Length) == 0, "metadata EOF does not advance to tiles");
            }
            Check(source.ReadByte() == 99, "next block is untouched and caller stream stays open");
        }
        LegacyR5AndUnifiedV16(w, payload, expected);
        CanonicalFingerprintChecks(w);
        ParentCampIdAndSchema33Checks();
        ClearTurnLocalStateAndLiveReloadParityChecks();
        Console.WriteLine("PASS: " + checks + " save codec assertions"); return checks;
    }

    private static void LegacyR5AndUnifiedV16(WorldState w, byte[] v11Payload, string expectedV11Fingerprint)
    {
        // Legacy r5 ANTHROPOCENE-12 (Int32 header + Binary XML + trailing history block) over non-seekable FragmentedStream + GZipStream.
        byte[] dummyHistory = new byte[] { 0x40, 0x04, (byte)'T', (byte)'e', (byte)'s', (byte)'t', 0x01 };
        byte[] legacy12 = BuildLegacyR5Envelope(v11Payload, "ANTHROPOCENE-12", null, dummyHistory);
        using (var fragmented = new FragmentedStream(legacy12))
        {
            var loaded12 = SaveCodec.Load(fragmented);
            Check(!fragmented.Closed, "legacy r5 v12 non-seeking PrefixedReadStream leaves source open");
            Check(SaveCodec.Fingerprint(loaded12) == expectedV11Fingerprint, "legacy r5 v12 loads via PrefixedReadStream without seeking");
            var a = SaveCodec.Load(SaveCodec.Save(w));
            new TurnResolver().Resolve(a, new Dictionary<int, List<Order>>());
            new TurnResolver().Resolve(loaded12, new Dictionary<int, List<Order>>());
            Check(SaveCodec.Fingerprint(a) == SaveCodec.Fingerprint(loaded12), "legacy r5 v12 continuation matches v11");
        }
        // Truncated trailing history block on legacy r5 v12 must be rejected.
        byte[] badLegacy12 = BuildLegacyR5Envelope(v11Payload, "ANTHROPOCENE-12", null, null, bw => { bw.Write(32); bw.Write(new byte[] { 1, 2, 3 }); });
        Reject(() => SaveCodec.Load(badLegacy12), "legacy r5 v12 rejects truncated history tail");

        // Legacy r5 ANTHROPOCENE-13, -14, -15 read-only migration into unified ANTHROPOCENE-16.
        byte[] legacy13 = BuildLegacyR5Envelope(v11Payload, "ANTHROPOCENE-13", null, dummyHistory);
        using (var frag13 = new FragmentedStream(legacy13))
            Check(SaveCodec.Fingerprint(SaveCodec.Load(frag13)) == expectedV11Fingerprint, "legacy r5 v13 loads cleanly");

        byte[] legacy14 = BuildLegacyR5Envelope(v11Payload, "ANTHROPOCENE-14", 1, dummyHistory, bw =>
        {
            bw.Write(w.Camps.Count);
            foreach (var camp in w.Camps.OrderBy(x => x.Id)) { bw.Write(camp.Id); bw.Write(true); bw.Write(0.72); }
        });
        using (var frag14 = new FragmentedStream(legacy14))
        {
            var loaded14 = SaveCodec.Load(frag14);
            Check(loaded14.Config.Neolithic.SubsistenceNeedsCovered && Math.Abs(loaded14.Camps[0].PhysicalClothingPerCapita.Value - 0.72) < 1e-12,
                "legacy r5 v14 restores SubsistenceNeedsCovered and PhysicalClothingPerCapita");
            byte[] upgraded16 = SaveCodec.Save(loaded14);
            using (var r = new BinaryReader(new MemoryStream(Unzip(upgraded16))))
                Check(r.ReadString() == "ANTHROPOCENE-16" && r.ReadUInt16() == SaveCodec.UnifiedMaskInt64Metadata, "saving v14 state upgrades cleanly to ANTHROPOCENE-16");
            var roundtrip16 = SaveCodec.Load(upgraded16);
            Check(SaveCodec.Fingerprint(roundtrip16) == SaveCodec.Fingerprint(loaded14) &&
                Math.Abs(roundtrip16.Camps[0].PhysicalClothingPerCapita.Value - 0.72) < 1e-12,
                "ANTHROPOCENE-16 roundtrips SubsistenceNeedsCovered and PhysicalClothingPerCapita without binary tails");
        }

        byte[] legacy15 = BuildLegacyR5Envelope(v11Payload, "ANTHROPOCENE-15", 5, dummyHistory, bw =>
        {
            bw.Write(w.Camps.Count);
            foreach (var camp in w.Camps.OrderBy(x => x.Id)) { bw.Write(camp.Id); bw.Write(true); bw.Write(0.64); }
            bw.Write((byte)3); // SettlingGraceOnce | PlantTentsEnabled
            bw.Write(1.75);    // ClothPerLightHousing
            bw.Write(w.Camps.Count);
            foreach (var camp in w.Camps.OrderBy(x => x.Id)) { bw.Write(camp.Id); bw.Write(true); bw.Write(45.5); bw.Write(12.25); }
        });
        using (var frag15 = new FragmentedStream(legacy15))
        {
            var loaded15 = SaveCodec.Load(frag15);
            Check(loaded15.Config.SettlingGraceOnce && loaded15.Config.PlantTentsEnabled &&
                loaded15.Config.Neolithic.SubsistenceNeedsCovered &&
                Math.Abs(loaded15.Config.Neolithic.ClothPerLightHousing - 1.75) < 1e-12 &&
                loaded15.Camps[0].SettledExpectationEstablished &&
                Math.Abs(loaded15.Camps[0].SettlingYears - 45.5) < 1e-12 &&
                Math.Abs(loaded15.Camps[0].SiteYears - 12.25) < 1e-12 &&
                Math.Abs(loaded15.Camps[0].PhysicalClothingPerCapita.Value - 0.64) < 1e-12,
                "legacy r5 v15 restores all Save14 and Save15 fields");
            byte[] saved16 = SaveCodec.Save(loaded15);
            using (var r = new BinaryReader(new MemoryStream(Unzip(saved16))))
                Check(r.ReadString() == "ANTHROPOCENE-16" && r.ReadUInt16() == SaveCodec.UnifiedMaskInt64Metadata, "v15 upgrades to ANTHROPOCENE-16");
            using var frag16 = new FragmentedStream(saved16);
            var reloaded16 = SaveCodec.Load(frag16);
            Check(SaveCodec.Fingerprint(reloaded16) == SaveCodec.Fingerprint(loaded15) &&
                reloaded16.Config.SettlingGraceOnce && reloaded16.Config.PlantTentsEnabled &&
                Math.Abs(reloaded16.Config.Neolithic.ClothPerLightHousing - 1.75) < 1e-12 &&
                reloaded16.Camps[0].SettledExpectationEstablished &&
                Math.Abs(reloaded16.Camps[0].SettlingYears - 45.5) < 1e-12 &&
                Math.Abs(reloaded16.Camps[0].SiteYears - 12.25) < 1e-12,
                "ANTHROPOCENE-16 fragmented roundtrip preserves all unified XML header fields");
            reloaded16.Camps[0].PhysicalClothingPerCapita = 1.5;
            Reject(() => SaveCodec.Save(reloaded16), "SaveCodec rejects out-of-range PhysicalClothingPerCapita");
            reloaded16.Camps[0].PhysicalClothingPerCapita = 0.5;
            reloaded16.Camps[0].SettlingYears = -1;
            Reject(() => SaveCodec.Save(reloaded16), "SaveCodec rejects negative SettlingYears");
            reloaded16.Camps[0].SettlingYears = 10;
            reloaded16.Camps[0].ParentCampId = -2;
            Reject(() => SaveCodec.Save(reloaded16), "SaveCodec rejects invalid ParentCampId < -1");
        }
    }

    private static void CanonicalFingerprintChecks(WorldState w)
    {
        // v11 canonical fingerprint payload
        byte[] snap11 = SaveCodec.SaveCanonicalFingerprintPayload(w);
        Check(SaveCodec.PayloadFingerprint(snap11) == SaveCodec.Fingerprint(w), "v11 canonical payload hashes directly to SaveCodec.Fingerprint");
        var loaded11 = SaveCodec.ValidateCanonicalFingerprintPayload(snap11);
        Check(SaveCodec.Fingerprint(loaded11) == SaveCodec.Fingerprint(w) && loaded11.Generation != null,
            "ValidateCanonicalFingerprintPayload loads v11 snapshot with exact fingerprint parity");
        // Normal save has non-null Generation and must be rejected as a canonical fingerprint snapshot.
        Reject(() => SaveCodec.ValidateCanonicalFingerprintPayload(SaveCodec.Save(w)), "ValidateCanonicalFingerprintPayload rejects non-canonical save carrying Generation");
        // Trailing bytes and mismatched expected fingerprint must fail validation.
        byte[] withTrailing = Unzip(snap11).Concat(new byte[] { 0x42 }).ToArray();
        Reject(() => SaveCodec.ValidateCanonicalFingerprintPayload(Zip(withTrailing)), "ValidateCanonicalFingerprintPayload rejects trailing payload bytes");
        byte[] tamperedPayload = Unzip(snap11);
        tamperedPayload[tamperedPayload.Length - 20] ^= 0xFF;
        Reject(() => SaveCodec.ValidateCanonicalFingerprintPayload(Zip(tamperedPayload), SaveCodec.Fingerprint(w)), "ValidateCanonicalFingerprintPayload rejects payload failing expected fingerprint");

        // v16 canonical fingerprint payload
        var v16World = SaveCodec.Load(SaveCodec.Save(w));
        v16World.Config.SettlingGraceOnce = true;
        v16World.Camps[0].SettlingYears = 25;
        byte[] snap16 = SaveCodec.SaveCanonicalFingerprintPayload(v16World);
        using (var r = new BinaryReader(new MemoryStream(Unzip(snap16))))
            Check(r.ReadString() == "ANTHROPOCENE-16", "canonical payload uses ANTHROPOCENE-16 when v16 extensions active");
        Check(SaveCodec.PayloadFingerprint(snap16) == SaveCodec.Fingerprint(v16World), "v16 canonical payload hashes directly to SaveCodec.Fingerprint");
        var loaded16 = SaveCodec.ValidateCanonicalFingerprintPayload(snap16, SaveCodec.Fingerprint(v16World));
        Check(SaveCodec.Fingerprint(loaded16) == SaveCodec.Fingerprint(v16World) && Math.Abs(loaded16.Camps[0].SettlingYears - 25) < 1e-12,
            "ValidateCanonicalFingerprintPayload validates and loads v16 canonical snapshot");

        // Legacy r5 v12 canonical payload loads via PrefixedReadStream too.
        byte[] dummyHistory = new byte[] { 0x40, 0x02, (byte)'O', (byte)'K', 0x01 };
        byte[] legacy12Snap = BuildLegacyR5Envelope(Unzip(snap11), "ANTHROPOCENE-12", null, dummyHistory);
        var loadedLegacy12 = SaveCodec.ValidateCanonicalFingerprintPayload(legacy12Snap);
        Check(SaveCodec.Fingerprint(loadedLegacy12) == SaveCodec.Fingerprint(w),
            "ValidateCanonicalFingerprintPayload accepts legacy r5 v12 canonical snapshot via PrefixedReadStream");
    }

    private static void ParentCampIdAndSchema33Checks()
    {
        // Legacy Camp XML without <ParentCampId> must default to -1 via OnDeserializing.
        var ser = new DataContractSerializer(typeof(Camp));
        var sample = new Camp { Id = 7, ParentCampId = 3 };
        string xml;
        using (var ms = new MemoryStream()) { ser.WriteObject(ms, sample); xml = Encoding.UTF8.GetString(ms.ToArray()); }
        string stripped = Regex.Replace(xml, "<ParentCampId>[^<]*</ParentCampId>", "");
        Check(stripped != xml, "Camp XML serializes ParentCampId");
        using (var ms = new MemoryStream(Encoding.UTF8.GetBytes(stripped)))
            Check(((Camp)ser.ReadObject(ms)).ParentCampId == -1, "absent ParentCampId in legacy save defaults to -1");

        // Real fission sets daughter.ParentCampId == parent.Id and survives save/load and Schema 33 DTO.
        var fw = new WorldGenerator().Generate(17, SimulationConfig.Small(2));
        fw.Config.FissionEnabled = true; fw.Config.FissionGainThreshold = 0; fw.Config.FissionDaughterMargin = 1;
        fw.Config.DemographicModel = DemographicModel.LegacyQoLNetGrowth;
        var parent = fw.Camps[0];
        parent.Population = 240; parent.PlantFood = 80000;
        parent.People.Progression.Era = Era.Neolithic; parent.People.Technology = Technology.Cultivation; parent.People.Technologies[(int)Technology.Cultivation] = true;
        ContactKnowledge.EndTurn(fw);
        foreach (int t in fw.Map.Radius(parent.Tile, 4)) parent.People.Memory.Explored.Add(t, fw.Turn);
        var fissionRecord = new TurnRecord { Turn = fw.Turn, StartDays = fw.Days, Duration = fw.Config.TurnDays };
        Fission.Resolve(fw, fissionRecord, new PhaseExecution(), new ResolutionMetrics());
        Check(parent.ParentCampId == -1, "founding camp retains ParentCampId == -1");
        var daughter = fw.Camps.FirstOrDefault(x => x.ParentCampId == parent.Id);
        Check(daughter != null && daughter.People.ParentSociety == parent.SocietyId, "Fission.Found records deterministic daughter.ParentCampId == parent.Id");
        var fwReloaded = SaveCodec.Load(SaveCodec.Save(fw));
        Check(fwReloaded.Camps.Single(x => x.Id == daughter.Id).ParentCampId == parent.Id &&
            fwReloaded.Camps.Single(x => x.Id == parent.Id).ParentCampId == -1,
            "ParentCampId survives save/load roundtrip");
        var daughterObs = new AgentObservationBuilder().Build(fwReloaded, daughter.Player);
        var daughterDto = ObservationContract.Deserialize(ObservationContract.Serialize(daughterObs, daughter.Mandate));
        Check(daughterDto.Schema == 33 && daughterObs.Settlements.Single().ParentCampId == parent.Id &&
            daughterDto.Settlements.Single().ParentCampId == parent.Id,
            "Schema 33 observation and DTO export ParentCampId");

        // Schema 33 timing (SmoothCalendar + SeasonPhase + Next/PreviousIntervalYears), ContactKnowledge.{ObservedDays, PopulationBand}, and Irrigation observations.
        var iw = AgriculturalTechnologyChecks.Fixture();
        iw.Config.SmoothCalendar = new SmoothCalendarSettings { Curve = SmoothCalendarCurve.EarlyExponential, Started = true, EpochDays = 0 };
        iw.Days = 365 * 10 + 91.25; // Season 1, phase 0.25
        iw.Config.TurnDays = SmoothCalendar.ExpectedDays(iw);
        iw.History.Add(new TurnRecord { Turn = 1, StartDays = 0, Duration = 365 * 20 });
        var ic = iw.Camps[0];
        ic.People.NeolithicTechnologies.Add(NeolithicTech.Irrigation);
        int riverSrc = iw.Map.Neighbors(ic.Tile).First(t => iw.Tiles[t].WaterBody != WaterKind.Saltwater &&
            (iw.Tiles[t].FreshwaterSource == FreshwaterSource.River || iw.Tiles[t].FreshwaterSource == FreshwaterSource.Lake));
        // Add a rival camp in vision (not on riverSrc or dryCandidateTile) to verify ContactKnowledge ObservedDays + PopulationBand AND zero rival leakage.
        int rivalTile = iw.Map.Radius(ic.Tile, 2).First(t => iw.Map.Distance(ic.Tile, t) == 2 && iw.Tiles[t].TraversableLand);
        var rivalSoc = new Society { Id = iw.NextId++, Player = 1, PolicySeed = 99 };
        rivalSoc.Progression.Era = Era.Neolithic; rivalSoc.Technology = Technology.Cultivation; rivalSoc.Technologies[(int)Technology.Cultivation] = true;
        iw.Societies.Add(rivalSoc);
        var rivalCamp = new Camp { Id = iw.NextId++, Player = 1, SocietyId = rivalSoc.Id, Tile = rivalTile, Population = 64, PlantFood = 5000 };
        rivalCamp.Bind(rivalSoc);
        iw.Camps.Add(rivalCamp);
        ContactKnowledge.EndTurn(iw);
        var footprintLand = iw.Map.Radius(ic.Tile, 1).Where(t => t != riverSrc && t != rivalTile && iw.Tiles[t].TraversableLand).OrderBy(t => t).ToArray();
        int irrigatedTile = footprintLand.First(t => iw.Map.Distance(riverSrc, t) == 1);
        int dryCandidateTile = footprintLand.First(t => t != irrigatedTile && iw.Map.Distance(riverSrc, t) == 1);
        for (int s = 0; s < 4; s++)
        {
            iw.Tiles[dryCandidateTile].Seasons[s].Moisture = 0.15f;
            iw.Tiles[dryCandidateTile].Elevation = iw.Tiles[riverSrc].Elevation;
            iw.Tiles[irrigatedTile].Elevation = iw.Tiles[riverSrc].Elevation;
        }
        iw.Tiles[dryCandidateTile].CultivationCapital = 0.5; iw.Tiles[dryCandidateTile].CultivationOperator = ic.Id;
        iw.Tiles[irrigatedTile].Irrigated = true; iw.Tiles[irrigatedTile].CultivationCapital = 0.5; iw.Tiles[irrigatedTile].CultivationOperator = ic.Id;
        iw.Canals = new List<CanalSegment>
        {
            new CanalSegment { Id = iw.NextId++, Operator = ic.Id, Source = riverSrc, From = riverSrc, Tile = irrigatedTile, Parent = -1, Construction = 1, ActiveDays = iw.Days, LastUpdatedDays = iw.Days, Throughput = iw.Config.Agriculture.AnnualThroughput, Condition = 0.9, FundedYears = 15 }
        };
        iw.IrrigatedFields = new List<IrrigatedField>
        {
            new IrrigatedField { Tile = irrigatedTile, Operator = ic.Id, Endpoint = iw.Canals[0].Id, Area = 1, Soil = 0.4, LastUpdatedDays = iw.Days, WaterService = 0.85 }
        };
        // Also add a foreign canal to verify owner-only filtering!
        iw.Canals.Add(new CanalSegment { Id = iw.NextId++, Operator = rivalCamp.Id, Source = riverSrc, From = riverSrc, Tile = rivalTile, Parent = -1, Construction = 1, ActiveDays = iw.Days, LastUpdatedDays = iw.Days, Throughput = iw.Config.Agriculture.AnnualThroughput, Condition = 1, FundedYears = 20 });

        string fpObsBefore = SaveCodec.Fingerprint(iw);
        var obs = new AgentObservationBuilder().Build(iw, ic.Player);
        string json = ObservationContract.Serialize(obs, ic.Mandate);
        var dto = ObservationContract.Deserialize(json);
        Check(dto.Schema == 33 && dto.SmoothCalendarActive && obs.SmoothCalendarActive, "Schema 33 exports SmoothCalendarActive");
        Check(Math.Abs(dto.NextIntervalYears - iw.Config.TurnDays / iw.Config.DaysPerYear) < 1e-9 &&
            Math.Abs(dto.PreviousIntervalYears - 20.0) < 1e-9 &&
            dto.Season == iw.Season && Math.Abs(dto.SeasonPhase - 0.25) < 1e-9,
            "Schema 33 exports NextIntervalYears, PreviousIntervalYears, Season, and SeasonPhase");
        var contact = dto.KnownSettlements.Single(k => k.Camp == rivalCamp.Id);
        Check(Math.Abs(contact.ObservedDays - iw.Days) < 1e-9 && contact.PopulationBand == ContactKnowledge.PopulationBand(64),
            "Schema 33 exports ContactKnowledge ObservedDays and PopulationBand");
        var settleDto = dto.Settlements.Single(s => s.Id == ic.Id);
        Check(settleDto.OwnedCanals.Length == 1 && settleDto.OwnedCanals[0].Tile == irrigatedTile &&
            settleDto.OwnedIrrigatedFields.Length == 1 && settleDto.OwnedIrrigatedFields[0].Tile == irrigatedTile &&
            settleDto.IrrigationOpportunity.Any(op => op.Target == dryCandidateTile && op.Source == riverSrc && op.Remaining > 0),
            "Schema 33 exports OwnedCanals, OwnedIrrigatedFields, and IrrigationOpportunity");
        Check(SaveCodec.Fingerprint(iw) == fpObsBefore, "Schema 33 observation build is strictly read-only");

        // Zero rival leakage check: mutate rival population, food, and foreign canal -> owner Schema 33 JSON stays byte-identical!
        rivalCamp.Population = 999; rivalCamp.PlantFood = 999999; iw.Canals[1].Condition = 0.2;
        int hidden = Enumerable.Range(0, iw.Tiles.Length).First(t => !obs.Tiles.ContainsKey(t));
        iw.Tiles[hidden].Food = 99999;
        Check(ObservationContract.Serialize(new AgentObservationBuilder().Build(iw, ic.Player), ic.Mandate) == json,
            "Schema 33 IrrigationOpportunity and contacts leak zero hidden rival or fog-of-war state");
    }

    private static void ClearTurnLocalStateAndLiveReloadParityChecks()
    {
        var cfg = SimulationConfig.Small(3);
        cfg.Agriculture = new AgriculturalTechnologySettings();
        cfg.Kilns = new KilnSettings();
        cfg.Weirs = new WeirSettings();
        cfg.Pastures = new PastureSettings();
        cfg.Livestock = new LivestockSettings();
        cfg.Expeditions = new ExpeditionSettings();
        cfg.Preservation = new FoodPreservationSettings();
        cfg.Civic = new CivicGovernanceSettings();
        cfg.Subsistence = new SubsistenceSettings();
        cfg.CorrectedAquaticSeasonalPressureEnabled = true;
        cfg.NeolithicFishingEnabled = true;
        cfg.NeolithicSailingEnabled = true;
        cfg.SmoothCalendar = new SmoothCalendarSettings { Curve = SmoothCalendarCurve.EarlyExponential };
        var live = new WorldGenerator().Generate(42, cfg);
        foreach (var camp in live.Camps)
        {
            camp.Population = 80;
            camp.PlantFood = 25000;
            camp.People.Progression.Era = Era.Neolithic;
            camp.People.Technology = Technology.Cultivation;
            camp.People.Technologies[(int)Technology.Cultivation] = true;
            camp.People.Technologies[(int)Technology.AnimalHusbandry] = true;
            camp.People.Technologies[(int)Technology.Watercraft] = true;
            foreach (string tech in NeolithicTech.FirstTier) camp.People.NeolithicTechnologies.Add(tech);
        }
        var resolver = new TurnResolver(new PhaseExecution(1));
        var policy = new HeuristicTribePolicy();
        var builder = new AgentObservationBuilder();

        // Warm up one turn, then branch reloaded = SaveCodec.Load(SaveCodec.Save(live)) and verify multi-turn bitwise parity.
        Dictionary<int, List<Order>> Decide(WorldState world)
        {
            var idx = new PlanningIndex(world);
            return world.Camps.OrderBy(x => x.Id).ToDictionary(x => x.Player, x => policy.Decide(builder.Build(world, x.Player, idx), x.Mandate).Orders);
        }
        resolver.Resolve(live, Decide(live));
        Check(live.Camps.All(x => x.KilnServiceUsed == 0 && x.ResolvedClothConsumed == 0 && x.ResolvedAnimalFabricConsumed == 0 &&
            x.DemographicDeficitMergeWeight == 0 && x.DraftRuntime == null && x.LivestockSavingsTarget == 0 &&
            x.PastureRuntime == null && x.ExpeditionRuntime == null && x.SanitationWaterDelivered == 0 &&
            x.ActiveSanitationCapital == 0 && !x.UseActiveSanitationCapital && x.TradeExports == null &&
            x.TradeOwed == null && x.TradeImports == null && x.GoodsStorage == null),
            "TurnResolver Close clears all allowlisted turn-local Camp fields");
        Check(live.Hunters.All(h => h.DemographicDeficitMergeWeight == 0), "TurnResolver Close clears turn-local Hunter fields");
        Check(live.Tiles.All(t => t.CultivationOperatingFraction == 0), "TurnResolver Close leaves zero stale CultivationOperatingFraction");

        // Explicit ClearTurnLocalState allowlist/exclusion check.
        var camp0 = live.Camps[0];
        var socBefore = camp0.People;
        var mapBefore = live.Map;
        var metricsBefore = live.TerrainMetrics;
        var matIdxBefore = MaterialAccessIndex.For(live);
        var pendingBefore = live.PendingTechnologyUnlocks;
        camp0.KilnServiceUsed = 9; camp0.ResolvedClothConsumed = 4; camp0.ResolvedAnimalFabricConsumed = 3;
        camp0.DemographicDeficitMergeWeight = 2; camp0.LivestockSavingsTarget = 5;
        camp0.SanitationWaterDelivered = 7; camp0.ActiveSanitationCapital = 8; camp0.UseActiveSanitationCapital = true;
        camp0.TradeExports = new double[2]; camp0.TradeOwed = new double[2]; camp0.TradeImports = new double[2];
        live.Tiles[camp0.Tile].CultivationOperatingFraction = 0.75;
        TurnResolver.ClearTurnLocalState(live);
        Check(camp0.KilnServiceUsed == 0 && camp0.ResolvedClothConsumed == 0 && camp0.ResolvedAnimalFabricConsumed == 0 &&
            camp0.DemographicDeficitMergeWeight == 0 && camp0.LivestockSavingsTarget == 0 &&
            camp0.SanitationWaterDelivered == 0 && camp0.ActiveSanitationCapital == 0 && !camp0.UseActiveSanitationCapital &&
            camp0.TradeExports == null && camp0.TradeOwed == null && camp0.TradeImports == null &&
            live.Tiles[camp0.Tile].CultivationOperatingFraction == 0,
            "ClearTurnLocalState clears every allowlisted turn-local field");
        Check(ReferenceEquals(camp0.People, socBefore) && ReferenceEquals(live.Map, mapBefore) &&
            ReferenceEquals(live.TerrainMetrics, metricsBefore) && ReferenceEquals(live.MaterialIndex, matIdxBefore) &&
            ReferenceEquals(live.PendingTechnologyUnlocks, pendingBefore),
            "ClearTurnLocalState preserves structural references and persistent caches");

        var reloaded = SaveCodec.Load(SaveCodec.Save(live));
        for (int t = 0; t < 3; t++)
        {
            var ordersLive = Decide(live);
            var ordersReloaded = Decide(reloaded);
            resolver.Resolve(live, ordersLive);
            resolver.Resolve(reloaded, ordersReloaded);
            Check(SaveCodec.Fingerprint(live) == SaveCodec.Fingerprint(reloaded),
                "live-vs-reload continuation matches bit-for-bit after turn " + (t + 1));
        }
    }
}
