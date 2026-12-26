using System;
using System.IO;
using System.Text;

namespace FrogTerrarium.Simulation
{
    /// <summary>Thrown when a save file cannot be read.</summary>
    public sealed class SaveFormatException : Exception
    {
        public SaveFormatException(string message) : base(message) { }
    }

    /// <summary>
    /// Versioned save and load for the whole World.
    ///
    /// File layout: 4-byte magic "FTSV", then a 32-bit format version, then the body.
    /// Rules for changing the format later (see docs/SAVE_FORMAT.md):
    ///   1. Never change how an old version is read. Add a new version instead.
    ///   2. Bump CurrentVersion, write the new layout in Write, and add a
    ///      ReadVn method plus a case in Read for the new number.
    ///   3. Keep a frozen sample of every version (see SaveCompatibilityTests) so the
    ///      tests prove old saves still load and upgrade.
    /// </summary>
    public static class SaveSystem
    {
        public const int CurrentVersion = 80;
        private static readonly byte[] Magic = { (byte)'F', (byte)'T', (byte)'S', (byte)'V' };

        public static void Write(Stream stream, World world)
        {
            if (world == null) throw new ArgumentNullException(nameof(world));
            using (var w = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true))
            {
                w.Write(Magic);
                w.Write(CurrentVersion);

                w.Write(world.Seed);
                w.Write(world.HalfSizeX);
                w.Write(world.HalfSizeZ);
                w.Write(world.SimTime);

                int streamCount = 0;
                foreach (var _ in world.Random.Streams) streamCount++;
                w.Write(streamCount);
                foreach (var kv in world.Random.Streams)
                {
                    w.Write(kv.Key);
                    w.Write(kv.Value.State);
                    w.Write(kv.Value.Increment);
                }

                var a = world.Agents;
                w.Write(a.NextId);
                w.Write(a.Count);
                for (int i = 0; i < a.Count; i++)
                {
                    w.Write(a.Id[i]);
                    w.Write((byte)a.Kind[i]);
                    w.Write(a.PosX[i]); w.Write(a.PosY[i]); w.Write(a.PosZ[i]);
                    w.Write(a.VelX[i]); w.Write(a.VelZ[i]);
                    w.Write(a.Hunger[i]); w.Write(a.Thirst[i]); w.Write(a.Fatigue[i]);
                    // Version 3 additions to each agent: comfort and brain state, age.
                    w.Write(a.Comfort[i]);
                    // Goals newer than version 12 are stored here as wander; the real goal follows in the version 13 block.
                    w.Write((byte)(a.Goal[i] > Goal.Retreat ? Goal.Wander : a.Goal[i]));
                    w.Write(a.GoalTime[i]);
                    w.Write(a.TargetId[i]);
                    w.Write(a.TargetX[i]); w.Write(a.TargetZ[i]);
                    w.Write(a.Age[i]); w.Write(a.Lifespan[i]);
                    w.Write(a.Timer[i]); w.Write(a.Cooldown[i]);
                    // Version 4 additions to each agent: species, life stage, family, stress and genes.
                    w.Write(a.Species[i]);
                    w.Write((byte)a.Sex[i]);
                    w.Write((byte)a.Stage[i]);
                    w.Write(a.Growth[i]);
                    w.Write(a.Stress[i]);
                    w.Write(a.MotherId[i]); w.Write(a.FatherId[i]); w.Write(a.MateId[i]);
                    w.Write(a.Gravid[i]); w.Write(a.BreedCooldown[i]);
                    a.Genes[i].Write(w);
                    a.MateGenes[i].Write(w);
                    // Version 5 additions to each agent: loneliness and territory.
                    w.Write(a.Social[i]);
                    w.Write(a.Retreat[i]);
                    w.Write(a.HasHome[i]);
                    w.Write(a.HomeX[i]); w.Write(a.HomeZ[i]);
                    // Version 6 addition to each agent: the species of the father of the eggs she carries.
                    // (Version 6 genes also carry mutations, hybrid mix and generation; see Genome.Write.)
                    w.Write(a.MateSpecies[i]);
                }

                // Version 2 additions: terrain, environment, devices.
                var t = world.Terrain;
                w.Write(t.PointsX);
                w.Write(t.PointsZ);
                w.Write(t.CellSize);
                w.Write(t.WaterLevel);
                for (int i = 0; i < t.Height.Length; i++) w.Write(t.Height[i]);
                for (int i = 0; i < t.Layer.Length; i++) w.Write((byte)t.Layer[i]);

                var env = world.Environment;
                w.Write(env.AmbientTemperature);
                w.Write(env.AmbientHumidity);
                w.Write(env.CellsX);
                w.Write(env.CellsZ);
                for (int i = 0; i < env.Temperature.Length; i++) w.Write(env.Temperature[i]);
                for (int i = 0; i < env.Humidity.Length; i++) w.Write(env.Humidity[i]);

                w.Write(world.Devices.NextId);
                w.Write(world.Devices.Count);
                foreach (var d in world.Devices.All)
                {
                    w.Write(d.Id);
                    w.Write((byte)d.Kind);
                    w.Write(d.X); w.Write(d.Z);
                    w.Write(d.Enabled);
                    w.Write(d.Setting); w.Write(d.Setting2);
                    w.Write(d.Supply); w.Write(d.Timer);
                    w.Write(d.Active);
                }

                // Version 4 addition: frogs that escaped and can be brought back.
                w.Write(world.Escaped.Count);
                foreach (var e in world.Escaped)
                {
                    w.Write(e.Id);
                    w.Write(e.Species);
                    w.Write((byte)e.Sex);
                    w.Write(e.Age); w.Write(e.Growth); w.Write(e.Lifespan);
                    w.Write(e.MotherId); w.Write(e.FatherId);
                    e.Genes.Write(w);
                    w.Write(e.Reason ?? "");
                    w.Write(e.Time);
                }

                // Version 5 addition: population controls.
                w.Write(world.BreedingEnabled);
                w.Write(world.BreedingLimit);
                w.Write(world.Rehomed);
                w.Write(world.EggsCollected);

                // Version 6 addition: mutations, hybrids and registered species.
                w.Write(world.MutationBoost);
                w.Write(world.DiscoveredMutations);
                w.Write(world.DiscoveredHybrids);
                w.Write(world.Registered.Count);
                foreach (var reg in world.Registered)
                {
                    w.Write(reg.Type);
                    w.Write(reg.Name ?? "");
                    w.Write(reg.Time);
                }

                // Version 7 addition: building and decoration parts.
                w.Write(world.Parts.NextId);
                w.Write(world.Parts.Count);
                foreach (var part in world.Parts.All)
                {
                    w.Write(part.Id);
                    w.Write((byte)part.Kind);
                    w.Write(part.X); w.Write(part.Z);
                    w.Write(part.Rotation);
                    w.Write(part.Scale);
                    w.Write(part.R); w.Write(part.G); w.Write(part.B);
                    w.Write(part.OnPartId);
                }

                // Version 8 addition: money mode.
                var eco = world.Economy;
                w.Write(eco.Enabled);
                w.Write(eco.Money);
                w.Write(eco.Reputation);
                w.Write(eco.ResearchPoints);
                w.Write(eco.Researched);
                w.Write(eco.Visitors);
                w.Write(eco.Sold);
                w.Write(eco.EarnedVisitors); w.Write(eco.EarnedSales); w.Write(eco.EarnedContracts);
                w.Write(eco.SpentPower); w.Write(eco.SpentUpkeep); w.Write(eco.SpentShop);
                w.Write(eco.NextContractId);
                w.Write(eco.ContractTimer);
                w.Write(eco.VisitorCarry);
                w.Write(eco.Contracts.Count);
                foreach (var c in eco.Contracts)
                {
                    w.Write(c.Id);
                    w.Write((byte)c.Kind);
                    w.Write(c.A); w.Write(c.B);
                    w.Write(c.Type);
                    w.Write(c.Needed); w.Write(c.Delivered);
                    w.Write(c.Reward);
                    w.Write(c.Deadline);
                    w.Write(c.Buyer ?? "");
                }

                // Version 9 addition: the style set and the style sets bought.
                w.Write(world.Style);
                w.Write(eco.StylesOwned);

                // Version 10 addition: cleaning, and each device's automation tier and target (same order as above).
                w.Write(world.Dirt);
                w.Write((byte)world.Cleaning);
                foreach (var d in world.Devices.All)
                {
                    w.Write((byte)d.Mode);
                    w.Write(d.Target);
                }

                // Version 11 addition: the map settings and the sandbox switches.
                var map = world.Map.Clamped();
                w.Write((byte)map.Biome);
                w.Write(map.Seed);
                w.Write(map.Size);
                w.Write(map.Hills); w.Write(map.Water); w.Write(map.Plants);
                w.Write((uint)world.Rules);

                // Version 12 addition: the scenario being played.
                var sc = world.Scenario;
                w.Write(sc != null);
                if (sc != null)
                {
                    w.Write(sc.Id);
                    w.Write((byte)sc.Status);
                    w.Write(sc.StartTime);
                    w.Write(sc.EndTime);
                    w.Write(sc.Escapes);
                    w.Write(sc.Done);
                    w.Write((byte)sc.Held.Length);
                    foreach (var held in sc.Held) w.Write(held);
                }

                // Version 13 addition: play. For each agent, in the same order as above: its goal,
                // boredom, fun, the playground piece it is riding and how far into the ride it is.
                for (int i = 0; i < a.Count; i++)
                {
                    w.Write((byte)(a.Goal[i] > Goal.Play ? Goal.Wander : a.Goal[i])); // a scare (Hide) is over in moments
                    w.Write(a.Play[i]);
                    w.Write(a.Fun[i]);
                    w.Write(a.RidePart[i]);
                    w.Write(a.RideTime[i]);
                }

                // Version 16 addition: the tank build (Mastery, nodes taken, healthy streak) and bonus money.
                var build = world.Build;
                w.Write(build.Xp);
                w.Write(build.Nodes);
                w.Write(build.HealthyMinutes);
                w.Write(world.Economy.EarnedBonus);

                // Version 17 addition: requests (daily, weekly and live visitor wishes).
                var board = world.Requests;
                w.Write(board.LastDay);
                w.Write(board.RerollDay);
                w.Write(board.Week);
                w.Write(board.NextId);
                w.Write(board.WishTimer);
                w.Write(board.Completed);
                w.Write(board.Open.Count);
                foreach (var q in board.Open)
                {
                    w.Write(q.Id);
                    w.Write((byte)q.Kind);
                    w.Write(q.A);
                    w.Write(q.Target);
                    w.Write(q.Progress);
                    w.Write(q.Day);
                    w.Write((byte)((q.Weekly ? 1 : 0) | (q.Live ? 2 : 0)));
                    w.Write(q.Deadline);
                    w.Write(q.Reward);
                    w.Write(q.Xp);
                    w.Write(q.Research);
                    w.Write(q.Giver ?? "");
                }

                // Version 18 addition: play moments (choice events, star frogs, shows, collection).
                var m = world.Moments;
                w.Write(m.ChoiceTimer);
                w.Write(m.Pending != null);
                if (m.Pending != null)
                {
                    w.Write((byte)m.Pending.Kind);
                    w.Write(m.Pending.A);
                    w.Write(m.Pending.Expires);
                }
                w.Write((byte)m.Marks.Length);
                foreach (int mark in m.Marks) w.Write(mark);
                var ids = new System.Collections.Generic.List<int>(m.Records.Keys);
                ids.Sort();
                w.Write(ids.Count);
                foreach (int id in ids)
                {
                    var rec = m.Records[id];
                    w.Write(rec.Id);
                    w.Write(rec.Rides); w.Write(rec.Shows); w.Write(rec.Children);
                    w.Write(rec.Discoveries); w.Write(rec.Wins); w.Write(rec.Escapes);
                    w.Write(rec.StarSince);
                }
                w.Write(m.Favourite);
                w.Write(m.HallOfFame.Count);
                foreach (var line in m.HallOfFame) w.Write(line);
                w.Write(m.ShowUntil);
                w.Write(m.NextShowAt);
                w.Write(m.SpeciesSeen);

                // Version 19 addition: each part's material and pattern (same order as the parts above).
                foreach (var part in world.Parts.All)
                {
                    w.Write((byte)part.Material);
                    w.Write((byte)part.Pattern);
                }

                // Version 20: story mode.
                var st = world.Story;
                w.Write(st != null);
                if (st != null)
                {
                    w.Write(st.Chapter);
                    w.Write(st.Beat);
                    w.Write(st.Ended);
                    w.Write(st.PipId);
                    w.Write(st.MateId);
                    w.Write(st.BaseVisitors);
                    w.Write(st.BaseContracts);
                    w.Write(st.BaseResearch);
                    w.Write(st.Held);
                    w.Write(st.Rival);
                    w.Write((byte)st.Marks.Length);
                    w.Write(st.Marks);
                }

                // Version 21: Chaos mode, and the story's beat start time and fair score.
                w.Write(world.Chaos);
                if (st != null)
                {
                    w.Write(st.BaseTime);
                    w.Write(st.Score);
                }

                // Version 27: each part's weathering (0-255) and whether its look is kept (same order as the parts).
                foreach (var part in world.Parts.All)
                {
                    w.Write(WearByte(part.Wear));
                    w.Write((byte)(part.KeepLook ? 1 : 0));
                }

                // Version 28: the table the tank stands on, and the tables bought.
                w.Write(world.Table);
                w.Write(world.Economy.TablesOwned);

                // Version 29: the back wall (choice, height, hidden), the room behind the glass, and the back walls bought.
                w.Write(world.BackWall);
                w.Write(world.BackWallHeight);
                w.Write(world.BackWallHidden);
                w.Write(world.Room);
                w.Write(world.Economy.BackWallsOwned);

                // Version 30: deep relief for the back wall (on, and bought). The climbing wall pieces are allowed.
                w.Write(world.BackWallDeep);
                w.Write(world.Economy.DeepReliefOwned);

                // Version 31: the table's finish and the add-ons on the table top.
                w.Write(world.TableFinish);
                w.Write(world.TableAddOns);

                // Version 32: nothing new is written; the new rooms behind the glass (classroom and on) are allowed.
                // Version 33: nothing new is written; the Mastery reward tables (5 and on) are allowed.

                // Version 34: the living wall (on, and bought).
                w.Write(world.BackWallLiving);
                w.Write(world.Economy.LivingWallOwned);

                // Version 35: back wall sections (how many, then sections 2 to 4's theme and height), and whether sections are bought.
                w.Write(world.BackWallSections);
                for (int i = 1; i < TankLooks.MaxWallSections; i++) w.Write(world.SectionWalls[i]);
                for (int i = 1; i < TankLooks.MaxWallSections; i++) w.Write(world.SectionHeights[i]);
                w.Write(world.Economy.WallSectionsOwned);

                // Version 36: the wall brush's shaping (columns, then every point row by row), and whether the brush is bought.
                var sculpt = world.WallSculpt;
                w.Write((short)sculpt.Cols);
                foreach (var v in sculpt.Values) w.Write(v);
                w.Write(world.Economy.WallSculptOwned);

                // Version 37: the side walls (bits: 1 left, 2 right), and whether they are bought.
                w.Write(world.SideWalls);
                w.Write(world.Economy.SideWallsOwned);

                // Version 38: nothing new is written; the wall features (parts 55 to 58) are allowed.
                // Version 39: nothing new is written; the ancient landmarks (parts 59 to 63) are allowed.

                // Version 40: the front glass's curve (0 flat, 1 bowfront, 2 deep bow), and whether it is bought.
                w.Write(world.Bowfront);
                w.Write(world.Economy.BowfrontOwned);

                // Version 41: nothing new is written; the Japanese garden (parts 64 to 68) is allowed.

                // Version 42: nothing new is written; the Chinese garden (parts 69 to 73) is allowed.

                // Version 43: nothing new is written; the old churches (parts 74 to 77) are allowed.

                // Version 44: nothing new is written; the famous landmarks (parts 78 to 82) are allowed.

                // Version 45: nothing new is written; the Nordic lands (parts 83 to 87) are allowed.

                // Version 46: nothing new is written; the Middle East and North Africa (parts 88 to 93) are allowed.
                // Versions 47 to 53: nothing new is written (more landmark sets, then theme sets).

                // Version 54: Alternative reality.
                var aw = world.Awakening;
                w.Write(aw.On);
                if (aw.On)
                {
                    w.Write(aw.Stage);
                    w.Write(aw.Leaps);
                    w.Write(aw.Charge);
                    w.Write(aw.NextLeap);
                    w.Write(aw.StartTime);
                    w.Write(aw.FirstLeapTime);
                    w.Write(aw.FirstFrog);
                    w.Write(aw.LastLeapFrog);
                    w.Write(aw.Health);
                    w.Write(aw.HealthTimer);
                    w.Write(aw.CardsSeen);
                    w.Write(aw.Pending);
                }

                // Version 55: how used to the keeper each agent is (0-255), in the same order as above.
                for (int i = 0; i < a.Count; i++) w.Write(TameByte(a.Tame[i]));

                // Version 56: each agent's favourite resting spot (has one, then X and Z if it has), same order.
                for (int i = 0; i < a.Count; i++)
                {
                    w.Write(a.HasHaunt[i]);
                    if (!a.HasHaunt[i]) continue;
                    w.Write(a.HauntX[i]);
                    w.Write(a.HauntZ[i]);
                }

                // Version 57: water lying on the ground (a flag, then every cell if any is wet) and fog on the four glass walls.
                var waterEnv = world.Environment;
                bool anyWet = false;
                for (int i = 0; i < waterEnv.Wet.Length && !anyWet; i++) anyWet = waterEnv.Wet[i] > 0f;
                w.Write(anyWet);
                if (anyWet) for (int i = 0; i < waterEnv.Wet.Length; i++) w.Write(waterEnv.Wet[i]);
                for (int k = 0; k < 4; k++) w.Write(waterEnv.GlassFog[k]);

                // Version 58: each plant's growth, health (0-255 each) and trouble, in the same order as the parts (plants only).
                foreach (var part in world.Parts.All)
                {
                    if (!PlantLife.IsPlant(part.Kind)) continue;
                    w.Write(WearByte(part.Growth));
                    w.Write(WearByte(part.Vigor));
                    w.Write((byte)part.Trouble);
                }

                // Version 59: the living soil (a flag, then every cell's waste, mold, springtails and isopods if any).
                var soil = world.Environment;
                bool anySoil = false;
                for (int i = 0; i < soil.Waste.Length && !anySoil; i++)
                    anySoil = soil.Waste[i] > 0f || soil.Mold[i] > 0f || soil.Springtails[i] > 0f || soil.Isopods[i] > 0f;
                w.Write(anySoil);
                if (anySoil)
                    for (int i = 0; i < soil.Waste.Length; i++)
                    {
                        w.Write(soil.Waste[i]);
                        w.Write(soil.Mold[i]);
                        w.Write(soil.Springtails[i]);
                        w.Write(soil.Isopods[i]);
                    }

                // Version 60: colour-morph and pattern genes (a flag, then for every agent its genes and
                // its mate's genes, then every escaped frog's, if any frog has any).
                bool anyMorph = false;
                for (int i = 0; i < a.Count && !anyMorph; i++) anyMorph = HasMorphGenes(a.Genes[i]) || HasMorphGenes(a.MateGenes[i]);
                foreach (var e in world.Escaped) anyMorph |= HasMorphGenes(e.Genes);
                w.Write(anyMorph);
                if (anyMorph)
                {
                    for (int i = 0; i < a.Count; i++) { WriteMorphGenes(w, a.Genes[i]); WriteMorphGenes(w, a.MateGenes[i]); }
                    foreach (var e in world.Escaped) WriteMorphGenes(w, e.Genes);
                }

                // Version 61: fruit flies (a flag, then every cell if any) and how rotten each fruit dish is
                // (0-255, in the same order as the parts, fruit dishes only).
                var flyEnv = world.Environment;
                FruitFlies.Recount(flyEnv);
                w.Write(flyEnv.AnyFlies);
                if (flyEnv.AnyFlies) for (int i = 0; i < flyEnv.Flies.Length; i++) w.Write(flyEnv.Flies[i]);
                foreach (var part in world.Parts.All)
                    if (FruitFlies.IsFruit(part.Kind)) w.Write(WearByte(part.Growth));

                // Version 62: frog dents (a flag, then every terrain point's dent in mm) and packed ground
                // (a flag, then every point's packing 0-255). The heights above already have the dents in them.
                var ground = world.Terrain;
                bool anyDent = false, anyFirm = false;
                for (int i = 0; i < ground.Dent.Length; i++) { anyDent |= ground.Dent[i] != 0; anyFirm |= ground.Firm[i] != 0; }
                w.Write(anyDent);
                if (anyDent) w.Write(ground.Dent);
                w.Write(anyFirm);
                if (anyFirm) w.Write(ground.Firm);

                // Version 63: the goal board (a flag, then the goals if there are any).
                WriteGoals(w, world.Goals);

                // Version 64: commissions (a flag, then the board if there is anything on it).
                WriteCommissions(w, world.Commissions);

                // Version 65: culture (a flag, then what the frogs made, wear and like if there is any).
                WriteCulture(w, world.Culture);

                // Version 66: nothing new is written; the awakened goals, requests, clients and choice cards are allowed.

                // Version 67: expeditions (a flag, then the trip, the finds and what has been discovered).
                WriteExpeditions(w, world);

                // Version 68: trouble (a flag, then its setting, what is coming or happening, and how the last ones went).
                WriteTroubles(w, world.Troubles);

                // Version 69: the frog derby (a flag, then the cups won and the frogs trained; never a race that is on).
                WriteDerby(w, world.Derby);

                // Version 70: factions (a flag, then the families, how they get on and the meeting that is on).
                WriteFactions(w, world.Factions);

                // Version 71: language, inventions and the far future (each a flag, then its state if there is any).
                WriteLanguage(w, world.Language);
                WriteTech(w, world.Tech);
                WriteFuture(w, world.Future);

                // Version 72: the copy kept from before awakening, and the last stage (each a flag, then its state if there is any).
                WriteBeyond(w, world);

                // Version 73: the goals and choice cards of stages 3 to 6 are allowed; such a card adds what it is about.
                if (m.Pending != null && m.Pending.OfLaterStage) { w.Write(m.Pending.First); w.Write(m.Pending.Second); }

                // Version 79: a round tank (its half-sizes are its radius) and how tall the glass is, and whether each is bought.
                w.Write(world.Round);
                w.Write(world.Glass);
                w.Write(world.Economy.RoundOwned);
                w.Write(world.Economy.TallGlassOwned);
            }
        }

        private static bool HasMorphGenes(in Genome g) => g.Morphs != 0 || g.SpotGene != 0f || g.SpotSizeGene != 0f || g.BandGene != 0f;

        private static void WriteMorphGenes(BinaryWriter w, in Genome g)
        {
            w.Write(g.Morphs);
            w.Write(g.SpotGene);
            w.Write(g.SpotSizeGene);
            w.Write(g.BandGene);
        }

        private static void ReadMorphGenes(BinaryReader r, ref Genome g)
        {
            ushort morphs = r.ReadUInt16();
            for (int m = 0; m < 8; m++)
            {
                int copies = (morphs >> (2 * m)) & 3;
                if (copies == 3 || (m >= Morphs.Count && copies != 0)) throw new SaveFormatException("Damaged save: bad morph genes.");
            }
            g.Morphs = morphs;
            g.SpotGene = TerrainGrid.Clamp(ReadFinite(r), -1f, 1f);
            g.SpotSizeGene = TerrainGrid.Clamp(ReadFinite(r), -1f, 1f);
            g.BandGene = TerrainGrid.Clamp(ReadFinite(r), -1f, 1f);
        }

        public static World Read(Stream stream)
        {
            var world = ReadAnyVersion(stream);
            world.Agents.RememberPositions(); // nothing has moved yet: draw everyone where they are
            return world;
        }

        private static World ReadAnyVersion(Stream stream)
        {
            using (var r = new BinaryReader(stream, Encoding.UTF8, leaveOpen: true))
            {
                byte[] magic = r.ReadBytes(Magic.Length);
                if (magic.Length != Magic.Length || magic[0] != Magic[0] || magic[1] != Magic[1] || magic[2] != Magic[2] || magic[3] != Magic[3])
                    throw new SaveFormatException("This is not a Frog Terrarium save file.");

                int version = r.ReadInt32();
                try
                {
                    var world = ReadVersion(r, version);
                    if (version < FirstAwakeningVersion) NoSpark(world);
                    if (version < FirstGoalsVersion) NoNewCardsOrOrders(world);
                    if (version < FirstAwakenedTiesVersion) NoAwakenedTies(world);
                    if (version < FirstExpeditionsVersion) NoGoalsFrom(world, TankGoalKind.BringHome);
                    if (version < FirstTroublesVersion) NoGoalsFrom(world, TankGoalKind.Trouble);
                    if (version < FirstDerbyVersion) { NoGoalsFrom(world, TankGoalKind.DerbyWin); NoRaceFlags(world); }
                    if (version < FirstLaterStagesVersion) NoLaterStages(world);
                    if (version < FirstBeyondVersion) NoBeyond(world);
                    if (version < FirstLaterTiesVersion) NoLaterTies(world);
                    if (version < FirstNewBiomesVersion) NoNewBiomes(world);
                    if (version < FirstSecondRoomsVersion) NoSecondRooms(world);
                    if (version < FirstPictureWallsVersion) NoPictureWalls(world);
                    if (version < FirstRopeBridgeVersion) OnlyPartsBefore(world, PartKind.RopeBridge);
                    if (version < FirstWovenFencesVersion) OnlyPartsBefore(world, PartKind.WattleFence);
                    return version < FirstThemeSetsVersion ? NoThemeSets(world) : world;
                }
                catch (EndOfStreamException)
                {
                    throw new SaveFormatException("Save file is cut short or damaged.");
                }
            }
        }

        /// <summary>The version that brought the theme sets' grounds and landmark requests.</summary>
        private const int FirstThemeSetsVersion = 53;
        /// <summary>The version that brought Alternative reality (and the Spark).</summary>
        private const int FirstAwakeningVersion = 54;

        /// <summary>The version that brought the goal board, 12 more choice cards and orders that need breeding.</summary>
        private const int FirstGoalsVersion = 63;

        /// <summary>The version that brought Alternative reality's goals, requests, clients and choice cards.</summary>
        private const int FirstAwakenedTiesVersion = 66;

        /// <summary>The version that brought expeditions, and the goals about them.</summary>
        private const int FirstExpeditionsVersion = 67;

        /// <summary>The version that brought trouble to prepare for.</summary>
        private const int FirstTroublesVersion = 68;

        /// <summary>The version that brought the frog derby and its race flags.</summary>
        private const int FirstDerbyVersion = 69;

        /// <summary>The version that brought stages 4 to 6 of Alternative reality.</summary>
        private const int FirstLaterStagesVersion = 71;

        /// <summary>No game before version 71 could write these, so an older save that has them is damaged.</summary>
        private static void NoLaterStages(World world)
        {
            OnlyPartsBefore(world, PartKind.FrogToolStone);
            bool bad = world.Awakening.Stage > 3 || world.Awakening.Pending > (int)AwakeningCard.FactionsReady + 1;
            foreach (var q in world.Requests.Open) bad |= q.Kind >= RequestKind.SettleFeud;
            var a = world.Agents;
            for (int i = 0; i < a.Count; i++) bad |= a.Kind[i] == AgentKind.Frog && Mutations.Copies(a.Genes[i].Alleles, Mutation.Upright) > 0;
            if (bad) throw new SaveFormatException("Damaged save: something from a newer version.");
        }

        /// <summary>The version that brought the last stage of Alternative reality.</summary>
        private const int FirstBeyondVersion = 72;

        /// <summary>No game before version 72 could write these, so an older save that has them is damaged.</summary>
        private static void NoBeyond(World world)
        {
            if (world.Awakening.Stage > 6 || world.Awakening.Pending > (int)AwakeningCard.Epilogue + 1 || world.Awakening.CardsSeen >> ((int)AwakeningCard.Epilogue + 1) != 0)
                throw new SaveFormatException("Damaged save: something from a newer version.");
        }

        /// <summary>The version that brought six more rooms and six more tables.</summary>
        private const int FirstSecondRoomsVersion = 76;

        /// <summary>No game before version 76 could write these, so an older save that has them is damaged.</summary>
        private static void NoSecondRooms(World world)
        {
            OnlyRoomsBefore(world, RoomLooks.FirstSecondSetRoom);
            OnlyTablesBefore(world, TankLooks.FirstThirdSetTable);
        }

        /// <summary>The version that brought the rope bridge and the gazebo: an older save with one is damaged.</summary>
        private const int FirstRopeBridgeVersion = 78;

        /// <summary>The version that brought the wattle and bamboo fences: an older save with one is damaged.</summary>
        private const int FirstWovenFencesVersion = 80;

        /// <summary>The version that brought the three pictures for the back wall.</summary>
        private const int FirstPictureWallsVersion = 77;

        /// <summary>No game before version 77 could write these, so an older save that has them is damaged.</summary>
        private static void NoPictureWalls(World world)
        {
            bool bad = world.Economy.BackWallsOwned >> TankLooks.FirstPictureBackWall != 0;
            foreach (byte wall in world.SectionWalls) bad |= wall >= TankLooks.FirstPictureBackWall;
            if (bad) throw new SaveFormatException("Damaged save: unknown back wall.");
        }

        /// <summary>The version that brought the goals and choice cards of stages 3 to 6 of Alternative reality.</summary>
        private const int FirstLaterTiesVersion = 73;

        /// <summary>No game before version 73 could write these, so an older save that has them is damaged.</summary>
        private static void NoLaterTies(World world)
        {
            NoGoalsFrom(world, TankGoalKind.HoldTalks);
            if (world.Moments.Pending != null && world.Moments.Pending.OfLaterStage) throw new SaveFormatException("Damaged save: something from a newer version.");
        }

        /// <summary>The version that brought six more biomes and the grounds that go with them.</summary>
        private const int FirstNewBiomesVersion = 74;

        /// <summary>No game before version 74 could write these, so an older save that has them is damaged.</summary>
        private static void NoNewBiomes(World world)
        {
            if (world.Map.Biome >= Biomes.FirstNewBiome || world.Style >= TankLooks.FirstBiomeStyle)
                throw new SaveFormatException("Damaged save: something from a newer version.");
        }

        private static void NoRaceFlags(World world)
        {
            foreach (var p in world.Parts.All)
                if (p.Kind >= PartKind.RaceFlag) throw new SaveFormatException("Damaged save: something from a newer version.");
        }

        /// <summary>Older games could not write goals from this kind on, so an older save that has them is damaged.</summary>
        private static void NoGoalsFrom(World world, TankGoalKind first)
        {
            bool bad = false;
            foreach (var g in world.Goals.Active) bad |= g != null && g.Kind >= first;
            foreach (var offers in world.Goals.Offers) bad |= offers.Exists(g => g.Kind >= first);
            if (bad) throw new SaveFormatException("Damaged save: something from a newer version.");
        }

        /// <summary>No game before version 66 could write these, so an older save that has them is damaged.</summary>
        private static void NoAwakenedTies(World world)
        {
            bool bad = world.Moments.Pending != null && world.Moments.Pending.Kind >= ChoiceKind.FrogGift;
            foreach (var q in world.Requests.Open) bad |= q.NeedsAwakening;
            foreach (var g in world.Goals.Active) bad |= g != null && g.NeedsAwakening;
            foreach (var offers in world.Goals.Offers) bad |= offers.Exists(g => g.NeedsAwakening);
            bad |= world.Commissions.Active != null && world.Commissions.Active.Info.Awake;
            bad |= world.Commissions.Offers.Exists(c => c.Info.Awake);
            foreach (var p in world.Commissions.Past) bad |= CommissionBoard.Clients[p.Client].Awake;
            if (bad) throw new SaveFormatException("Damaged save: something from a newer version.");
        }

        /// <summary>No game before version 63 could write these, so a save that has them is damaged.</summary>
        private static void NoNewCardsOrOrders(World world)
        {
            if (world.Moments.Pending != null && world.Moments.Pending.Kind > ChoiceKind.Journalist)
                throw new SaveFormatException("Damaged save: unknown choice event.");
            foreach (var c in world.Economy.Contracts)
                if (c.NeedsBreeding) throw new SaveFormatException("Damaged save: unknown contract.");
        }

        private static World ReadVersion(BinaryReader r, int version)
        {
            switch (version)
            {
                case 1: return WithClassicMap(ReadV1(r));
                case 2: return WithClassicMap(ReadV2(r));
                case 3: return WithClassicMap(ReadV3(r));
                case 4: return WithClassicMap(ReadV4(r));
                case 5: return WithClassicMap(ReadV5(r));
                case 6: return WithClassicMap(ReadV6(r));
                case 7: return WithClassicMap(ReadV7(r));
                case 8: return WithClassicMap(ReadV8(r));
                case 9: return WithClassicMap(ReadV9(r));
                case 10: return WithClassicMap(ReadV10(r));
                case 11: return ReadV11(r);
                case 12: return ReadV12(r);
                case 13: return OnlyPartsBefore(ReadV13(r), PartKind.Elevator);
                case 14: return OnlyPartsBefore(ReadV13(r), PartKind.Stage); // the same layout; elevators and teleporter pads are allowed
                case 15: return OnlyPartsBefore(ReadV13(r), PartKind.SteppingStones); // the same layout; the frog band and rec room pieces are allowed
                case 16: return OnlyPartsBefore(ReadV16(r), PartKind.SteppingStones);
                case 17: return OnlyPartsBefore(ReadV17(r), PartKind.SteppingStones);
                case 18: return OnlyPartsBefore(ReadV18(r), PartKind.SteppingStones);
                case 19: return OnlyPartsBefore(ReadV19(r), PartKind.SteppingStones);
                case 20: return OnlyPartsBefore(ReadV20(r), PartKind.SteppingStones);
                case 21: return OnlyPartsBefore(ReadV21(r), PartKind.SteppingStones);
                case 22: return OnlyPartsBefore(ReadV21(r), PartKind.PicketFence);
                case 23: return OnlyPartsBefore(ReadV21(r), PartKind.LampPost);
                case 24: return OnlyPartsBefore(ReadV21(r), PartKind.TallWall);
                case 25: return OnlyPartsBefore(ReadV21(r), PartKind.Brick);
                case 26: return ReadV21(r); // the same layout; the part 6 bricks and structures are allowed
                case 27: return OnlyPartsBefore(ReadV27(r), PartKind.WallLedge);
                case 28: return OnlyTablesBefore(OnlyPartsBefore(ReadV28(r), PartKind.WallLedge), 3);
                case 29: return OnlyRoomsBefore(OnlyTablesBefore(OnlyPartsBefore(ReadV29(r), PartKind.WallLedge), 3), FirstNewRoom);
                case 30: return NoWallFeatures(OnlyRoomsBefore(OnlyTablesBefore(ReadV30(r), 3), FirstNewRoom));
                case 31: return NoWallFeatures(OnlyTablesBefore(OnlyRoomsBefore(ReadV31(r), FirstNewRoom), TankLooks.FirstRewardTable));
                case 32: return NoWallFeatures(OnlyTablesBefore(ReadV31(r), TankLooks.FirstRewardTable)); // the same layout; the new rooms are allowed
                case 33: return NoWallFeatures(ReadV31(r)); // the same layout; the reward tables are allowed
                case 34: return NoWallFeatures(ReadV34(r));
                case 35: return NoWallFeatures(ReadV35(r));
                case 36: return NoWallFeatures(ReadV36(r));
                case 37: return NoWallFeatures(ReadV37(r));
                case 38: return NoLandmarks(ReadV37(r)); // the same layout; the wall features (waterfall, cave, basking rock, cricket colony) are allowed
                case 39: return NoJapaneseGarden(ReadV37(r)); // the same layout; the ancient landmarks (pyramid, obelisk, frog sphinx, stepped temple, ball court) are allowed
                case 40: return NoJapaneseGarden(ReadV40(r));
                case 41: return NoChineseGarden(ReadV40(r)); // the same layout; the Japanese garden (pagoda, torii gate, moon bridge, stone lantern, tea house) is allowed
                case 42: return NoOldChurches(ReadV40(r)); // the same layout; the Chinese garden (pavilion, moon gate, zigzag bridge, great wall, watchtower) is allowed
                case 43: return NoFamousLandmarks(ReadV40(r)); // the same layout; the old churches (Gothic chapel, onion-dome church, bell tower, cloister arches) are allowed
                case 44: return NoNordicLands(ReadV40(r)); // the same layout; the famous landmarks (leaning tower, lattice tower, clock tower, standing stones, arena ruin) are allowed
                case 45: return NoMiddleEast(ReadV40(r)); // the same layout; the Nordic lands (stave church, longhouse, longship, rune stone, fishing cabin) are allowed
                case 46: return NoLatinAmerica(ReadV40(r)); // the same layout; the Middle East and North Africa (palace, minaret, fountain, souk stall, tent, windcatcher) are allowed
                case 47: return NoAfrica(ReadV40(r)); // the same layout; Mexico and Latin America (mission church, hacienda, papel picado, Andean terraces) are allowed
                case 48: return NoSouthAsia(ReadV40(r)); // the same layout; Africa (stone enclosure, thatched hut, painted wall, baobab tree house) is allowed
                case 49: return NoEuropePacific(ReadV40(r)); // the same layout; South and Southeast Asia (palace, stepwell, stilt house, temple tower) are allowed
                case 50: return NoFrontierTown(ReadV40(r)); // the same layout; Europe and the Pacific (windmill, chalet, Greek chapel, Venetian bridge, moai, overwater hut) are allowed
                case 51: return NoOpenRange(ReadV40(r)); // the same layout; the Western frontier town (saloon, store, water tower, hitching rail, chapel) is allowed
                case 52: return ReadV40(r); // the same layout; the wild West's open range (cacti, tumbleweeds, wagon, mine, wind pump, cabin, campfire) is allowed
                case 53: return ReadV40(r); // the same layout; the theme sets' grounds and landmark requests are allowed
                case 54: return ReadV54(r);
                case 55: return ReadV55(r);
                case 56: return ReadV56(r);
                case 57: return ReadV57(r);
                case 58: return ReadV58(r);
                case 59: return ReadV59(r);
                case 60: return ReadV60(r);
                case 61: return ReadV61(r);
                case 62: return ReadV62(r);
                case 63: return ReadV63(r);
                case 64: return OnlyPartsBefore(ReadV64(r), PartKind.PebbleStack);
                case 65:
                case 66: return OnlyPartsBefore(ReadV65(r), PartKind.Bromeliad); // the same layout; see NoAwakenedTies
                case 67: return ReadV67(r);
                case 68: return ReadV68(r);
                case 69: return ReadV69(r);
                case 70: return ReadV70(r);
                case 71: return ReadV71(r);
                case 72: return ReadV72(r);
                case 73: return OnlySpeciesBefore(ReadV73(r), 6);
                case 74: return OnlySpeciesBefore(ReadV73(r), 6); // the same layout; the new biomes and their grounds are allowed (see NoNewBiomes)
                case 75: return ReadV73(r); // the same layout, with species 6 to 11
                case 76: return ReadV73(r); // the same layout; the new rooms and tables are allowed (see NoSecondRooms)
                case 77: return ReadV73(r); // the same layout; the picture back walls are allowed (see NoPictureWalls)
                case 78: return ReadV73(r); // the same layout; the rope bridge and the gazebo are allowed
                case 79: return ReadV79(r);
                case 80: return ReadV79(r); // the same layout; the wattle and bamboo fences are allowed
                default:
                    if (version > CurrentVersion)
                        throw new SaveFormatException($"Save is version {version}, made by a newer game. This game reads up to version {CurrentVersion}.");
                    throw new SaveFormatException($"Unknown save version {version}.");
            }
        }

        public static byte[] ToBytes(World world)
        {
            using (var ms = new MemoryStream())
            {
                Write(ms, world);
                return ms.ToArray();
            }
        }

        public static World FromBytes(byte[] data)
        {
            using (var ms = new MemoryStream(data, writable: false)) return Read(ms);
        }

        /// <summary>Writes to a temporary file first, then swaps it in, so a crash mid-save never destroys the old save.</summary>
        public static void WriteFile(string path, World world)
        {
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            string tmp = path + ".tmp";
            File.WriteAllBytes(tmp, ToBytes(world));
            if (File.Exists(path)) File.Replace(tmp, path, null);
            else File.Move(tmp, path);
        }

        public static World ReadFile(string path) => FromBytes(File.ReadAllBytes(path));

        /// <summary>
        /// Version 1: seed, tank size, clock, random streams and agents. There was no terrain yet
        /// (the floor was flat at height 0), so the tank gets flat default ground and agents are
        /// placed on top of it.
        /// </summary>
        private static World ReadV1(BinaryReader r)
        {
            var world = ReadV1Body(r, extendedAgents: false);
            var a = world.Agents;
            for (int i = 0; i < a.Count; i++) a.PosY[i] = MovementSystem.SurfaceHeight(world, a.PosX[i], a.PosZ[i]);
            GiveOldAgentsDefaults(world);
            GiveOldFrogsLifeDetails(world);
            return world;
        }

        /// <summary>Version 2: everything in version 1, then terrain, environment and devices.</summary>
        private static World ReadV2(BinaryReader r)
        {
            var world = ReadV1Body(r, extendedAgents: false);
            ReadTerrainEnvironmentDevices(r, world, DeviceKind.Mister);
            GiveOldAgentsDefaults(world);
            GiveOldFrogsLifeDetails(world);
            return world;
        }

        /// <summary>Version 3: like version 2, but each agent also stores comfort, brain state and age, and feeders exist.</summary>
        private static World ReadV3(BinaryReader r)
        {
            var world = ReadV1Body(r, extendedAgents: true);
            ReadTerrainEnvironmentDevices(r, world, DeviceKind.Feeder);
            GiveOldFrogsLifeDetails(world);
            return world;
        }

        /// <summary>Version 4: like version 3, but frogs also store species, life stage, family, stress and genes, and escaped frogs are kept.</summary>
        private static World ReadV4(BinaryReader r)
        {
            var world = ReadV1Body(r, extendedAgents: true, lifeDetails: true);
            ReadTerrainEnvironmentDevices(r, world, DeviceKind.Feeder);
            ReadEscaped(r, world);
            return world;
        }

        /// <summary>
        /// Version 5: like version 4, but each frog also stores loneliness and its territory, and the
        /// population controls (breeding switch, frog limit, rehomed and collected counts) are kept.
        /// </summary>
        private static World ReadV5(BinaryReader r)
        {
            var world = ReadV1Body(r, extendedAgents: true, lifeDetails: true, social: true);
            ReadTerrainEnvironmentDevices(r, world, DeviceKind.Feeder);
            ReadEscaped(r, world);
            world.BreedingEnabled = r.ReadBoolean();
            world.BreedingLimit = ReadCount(r, World.MaxAgents);
            world.Rehomed = ReadCount(r, int.MaxValue);
            world.EggsCollected = ReadCount(r, int.MaxValue);
            return world;
        }

        /// <summary>
        /// Version 6: like version 5, but genes also carry mutations, hybrid mix and generations, each
        /// frog stores the species of the father of the eggs she carries, and the mutation boost switch,
        /// discoveries and registered species are kept.
        /// </summary>
        private static World ReadV6(BinaryReader r) => ReadV6Body(r);

        /// <summary>Saves from before version 11 have no map settings: they show as the classic biome with their own seed and size.</summary>
        private static World WithClassicMap(World world)
        {
            var map = MapSettings.Classic(world.Seed);
            map.Size = (byte)TankLooks.SizeIndex(world);
            world.Map = map;
            return world;
        }

        /// <summary>Version 11: everything in version 10, then the map settings and the sandbox switches.</summary>
        private static World ReadV11(BinaryReader r)
        {
            var world = ReadV10(r);
            byte biome = r.ReadByte();
            if (biome >= Biomes.All.Length) throw new SaveFormatException("Damaged save: unknown biome.");
            var map = new MapSettings
            {
                Biome = (Biome)biome,
                Seed = r.ReadUInt64(),
                Size = r.ReadByte(),
                Hills = r.ReadSingle(), Water = r.ReadSingle(), Plants = r.ReadSingle(),
            };
            world.Map = map.Clamped();
            world.Rules = (SandboxRules)r.ReadUInt32() & Sandbox.Known;
            return world;
        }

        /// <summary>Version 12: everything in version 11, then the scenario being played (if any).</summary>
        private static World ReadV12(BinaryReader r)
        {
            var world = ReadV11(r);
            if (!r.ReadBoolean()) return world;
            var s = new ScenarioState { Id = r.ReadByte() };
            byte status = r.ReadByte();
            if (status > (byte)ScenarioStatus.Lost || Scenarios.Find(s.Id) == null)
                throw new SaveFormatException("Damaged save: unknown scenario.");
            s.Status = (ScenarioStatus)status;
            s.StartTime = r.ReadDouble();
            s.EndTime = r.ReadDouble();
            s.Escapes = ReadCount(r, int.MaxValue);
            s.Done = r.ReadUInt32();
            int goals = r.ReadByte();
            if (goals > Scenarios.MaxGoals) throw new SaveFormatException("Damaged save: bad scenario goals.");
            s.Held = new float[goals];
            for (int k = 0; k < goals; k++)
            {
                s.Held[k] = r.ReadSingle();
                if (float.IsNaN(s.Held[k])) throw new SaveFormatException("Damaged save: bad scenario goals.");
            }
            if (s.Status == ScenarioStatus.Lost) s.Reason = Scenarios.LoseReason(world);
            if (s.Reason.Length == 0 && s.Status == ScenarioStatus.Lost) s.Reason = "The scenario was lost.";
            world.Scenario = s;
            return world;
        }

        /// <summary>Refuses a save holding part kinds that did not exist yet in its version.</summary>
        private static World OnlyPartsBefore(World world, PartKind firstNew)
        {
            foreach (var p in world.Parts.All)
                if (p.Kind >= firstNew) throw new SaveFormatException("Damaged save: unknown building part.");
            return world;
        }

        /// <summary>Refuses a save holding frogs of species that did not exist yet in its version.</summary>
        private static World OnlySpeciesBefore(World world, byte firstNew)
        {
            var a = world.Agents;
            for (int i = 0; i < a.Count; i++)
                if (a.Species[i] >= firstNew || a.MateSpecies[i] >= firstNew || a.Genes[i].HybridSpecies >= firstNew)
                    throw new SaveFormatException("Damaged save: unknown frog species.");
            foreach (var e in world.Escaped)
                if (e.Species >= firstNew) throw new SaveFormatException("Damaged save: unknown frog species.");
            return world;
        }

        /// <summary>Version 13: everything in version 12, then each agent's goal and play state.</summary>
        private static World ReadV13(BinaryReader r)
        {
            var world = ReadV12(r);
            var a = world.Agents;
            for (int i = 0; i < a.Count; i++)
            {
                byte goal = r.ReadByte();
                if (goal > (byte)Goal.Play) throw new SaveFormatException("Damaged save: unknown goal.");
                a.Goal[i] = (Goal)goal;
                float play = r.ReadSingle(), fun = r.ReadSingle();
                int ride = r.ReadInt32();
                float rideTime = r.ReadSingle();
                if (float.IsNaN(play) || float.IsNaN(fun) || float.IsNaN(rideTime)) throw new SaveFormatException("Damaged save: bad play values.");
                a.Play[i] = TerrainGrid.Clamp(play, 0f, 1f);
                a.Fun[i] = TerrainGrid.Clamp(fun, 0f, 1f);
                var piece = world.Parts.Find(ride);
                bool riding = piece != null && (Playground.IsPiece(piece.Kind) || WallWalks.Takes(piece.Kind)) && a.IsLandFrog(i); // on a ride, or up on a wall
                a.RidePart[i] = riding ? ride : 0;
                a.RideTime[i] = riding ? Math.Max(0f, rideTime) : 0f;
            }
            return world;
        }

        /// <summary>Version 16: everything in version 15, then the tank build and bonus money.</summary>
        private static World ReadV16(BinaryReader r)
        {
            var world = ReadV13(r);
            var build = world.Build;
            build.Xp = r.ReadInt64();
            build.Nodes = r.ReadUInt64();
            build.HealthyMinutes = r.ReadInt32();
            double bonus = r.ReadDouble();
            if (build.Xp < 0 || build.HealthyMinutes < 0 || !TankBuild.IsValid(build.Nodes) || double.IsNaN(bonus))
                throw new SaveFormatException("Damaged save: bad tank build.");
            world.Economy.EarnedBonus = bonus;
            return world;
        }

        /// <summary>Version 17: everything in version 16, then the requests.</summary>
        private static World ReadV17(BinaryReader r)
        {
            var world = ReadV16(r);
            var board = world.Requests;
            board.LastDay = r.ReadInt32();
            board.RerollDay = r.ReadInt32();
            board.Week = r.ReadInt32();
            board.NextId = r.ReadInt32();
            board.WishTimer = r.ReadSingle();
            board.Completed = r.ReadInt32();
            if (float.IsNaN(board.WishTimer) || board.Completed < 0) throw new SaveFormatException("Damaged save: bad requests.");
            int count = ReadCount(r, 100);
            for (int k = 0; k < count; k++)
            {
                var q = new Request { Id = r.ReadInt32() };
                byte kind = r.ReadByte();
                if (kind > (byte)RequestKind.FrogBuilt) throw new SaveFormatException("Damaged save: unknown request.");
                q.Kind = (RequestKind)kind;
                q.A = r.ReadByte();
                q.Target = r.ReadInt32();
                q.Progress = r.ReadSingle();
                q.Day = r.ReadInt32();
                byte flags = r.ReadByte();
                q.Weekly = (flags & 1) != 0;
                q.Live = (flags & 2) != 0;
                q.Deadline = r.ReadDouble();
                q.Reward = r.ReadSingle();
                q.Xp = r.ReadInt32();
                q.Research = r.ReadByte();
                q.Giver = r.ReadString();
                if (!q.DetailsFit || float.IsNaN(q.Progress) || float.IsNaN(q.Reward) || double.IsNaN(q.Deadline) || q.Target < 0 || q.Xp < 0)
                    throw new SaveFormatException("Damaged save: bad request.");
                board.Open.Add(q);
            }
            return world;
        }

        /// <summary>Version 18: everything in version 17, then the play moments.</summary>
        private static World ReadV18(BinaryReader r)
        {
            var world = ReadV17(r);
            var m = world.Moments;
            m.ChoiceTimer = r.ReadSingle();
            if (float.IsNaN(m.ChoiceTimer)) throw new SaveFormatException("Damaged save: bad play moments.");
            if (r.ReadBoolean())
            {
                byte kind = r.ReadByte();
                if (kind >= MomentBoard.ChoiceKinds) throw new SaveFormatException("Damaged save: unknown choice event.");
                var c = new Choice { Kind = (ChoiceKind)kind, A = r.ReadByte(), Expires = r.ReadDouble() };
                if (c.A >= SpeciesCatalog.Frogs.Length || double.IsNaN(c.Expires)) throw new SaveFormatException("Damaged save: bad choice event.");
                m.Pending = c;
            }
            int marks = r.ReadByte();
            for (int k = 0; k < marks; k++)
            {
                int v = r.ReadInt32();
                if (k < m.Marks.Length) m.Marks[k] = v;
            }
            int records = ReadCount(r, 100000);
            for (int k = 0; k < records; k++)
            {
                var rec = new FrogRecord { Id = r.ReadInt32() };
                rec.Rides = r.ReadInt32(); rec.Shows = r.ReadInt32(); rec.Children = r.ReadInt32();
                rec.Discoveries = r.ReadInt32(); rec.Wins = r.ReadInt32(); rec.Escapes = r.ReadInt32();
                rec.StarSince = r.ReadDouble();
                if (double.IsNaN(rec.StarSince)) throw new SaveFormatException("Damaged save: bad frog record.");
                m.Records[rec.Id] = rec;
            }
            m.Favourite = r.ReadInt32();
            int hall = ReadCount(r, MomentBoard.MaxHallOfFame);
            for (int k = 0; k < hall; k++) m.HallOfFame.Add(r.ReadString());
            m.ShowUntil = r.ReadDouble();
            m.NextShowAt = r.ReadDouble();
            m.SpeciesSeen = r.ReadUInt32();
            if (double.IsNaN(m.ShowUntil) || double.IsNaN(m.NextShowAt)) throw new SaveFormatException("Damaged save: bad show times.");
            return world;
        }

        /// <summary>Version 19: everything in version 18, then each part's material and pattern.</summary>
        private static World ReadV19(BinaryReader r)
        {
            var world = ReadV18(r);
            foreach (var p in world.Parts.All)
            {
                byte material = r.ReadByte(), pattern = r.ReadByte();
                if (material >= PartMaterials.All.Length || pattern >= PartMaterials.PatternCount)
                    throw new SaveFormatException("Damaged save: unknown building material.");
                p.Material = (PartMaterial)material;
                p.Pattern = (PartPattern)pattern;
                PartMaterials.Clean(p);
            }
            return world;
        }

        /// <summary>Version 20: everything in version 19, then story mode.</summary>
        private static World ReadV20(BinaryReader r)
        {
            var world = ReadV19(r);
            if (!r.ReadBoolean()) return world;
            var st = new StoryState
            {
                Chapter = r.ReadByte(),
                Beat = r.ReadByte(),
                Ended = r.ReadBoolean(),
                PipId = r.ReadInt32(),
                MateId = r.ReadInt32(),
                BaseVisitors = r.ReadInt64(),
                BaseContracts = r.ReadDouble(),
                BaseResearch = r.ReadInt32(),
                Held = r.ReadSingle(),
                Rival = r.ReadSingle(),
            };
            int marks = r.ReadByte();
            byte[] values = r.ReadBytes(marks);
            if (values.Length != marks) throw new EndOfStreamException();
            for (int k = 0; k < marks && k < st.Marks.Length; k++) st.Marks[k] = values[k];
            bool badPlace = !st.Ended && Story.BeatOf(st.Chapter, st.Beat) == null;
            if (badPlace || double.IsNaN(st.BaseContracts) || float.IsNaN(st.Held) || float.IsNaN(st.Rival))
                throw new SaveFormatException("Damaged save: bad story progress.");
            world.Story = st;
            return world;
        }

        /// <summary>Version 21: everything in version 20, then Chaos mode and two more story numbers.</summary>
        private static World ReadV21(BinaryReader r)
        {
            var world = ReadV20(r);
            world.Chaos = r.ReadBoolean();
            var st = world.Story;
            if (st == null) return world;
            st.BaseTime = r.ReadDouble();
            st.Score = r.ReadInt32();
            if (double.IsNaN(st.BaseTime) || st.Score < 0) throw new SaveFormatException("Damaged save: bad story progress.");
            return world;
        }

        /// <summary>Version 27: everything in version 21, then each part's weathering and kept-look flag.</summary>
        private static World ReadV27(BinaryReader r)
        {
            var world = ReadV21(r);
            foreach (var p in world.Parts.All)
            {
                byte wear = r.ReadByte(), flags = r.ReadByte();
                if (flags > 1) throw new SaveFormatException("Damaged save: bad weathering.");
                p.Wear = wear / 255f;
                p.KeepLook = flags == 1;
            }
            return world;
        }

        private static World ReadV28(BinaryReader r)
        {
            var world = ReadV27(r);
            byte table = r.ReadByte();
            if (table >= TankLooks.Tables.Length) throw new SaveFormatException("Damaged save: unknown table.");
            world.Table = table;
            world.Economy.TablesOwned = r.ReadUInt32();
            return world;
        }

        private static World ReadV29(BinaryReader r)
        {
            var world = ReadV28(r);
            byte wall = r.ReadByte(), height = r.ReadByte();
            bool hidden = r.ReadBoolean();
            byte room = r.ReadByte();
            if (wall >= TankLooks.BackWalls.Length || height < TankLooks.MinBackWallHeight || height > TankLooks.MaxBackWallHeight
                || room >= RoomLooks.RoomNames.Length)
                throw new SaveFormatException("Damaged save: unknown back wall or room.");
            world.BackWall = wall;
            world.BackWallHeight = height;
            world.BackWallHidden = hidden;
            world.Room = room;
            world.Economy.BackWallsOwned = r.ReadUInt32();
            return world;
        }

        private static World ReadV30(BinaryReader r)
        {
            var world = ReadV29(r);
            world.BackWallDeep = ReadFlag(r);
            world.Economy.DeepReliefOwned = ReadFlag(r);
            return world;
        }

        private static World ReadV31(BinaryReader r)
        {
            var world = ReadV30(r);
            byte finish = r.ReadByte(), addOns = r.ReadByte();
            if (finish >= TableShapes.Finishes.Length || addOns > TableShapes.AllAddOns)
                throw new SaveFormatException("Damaged save: unknown table finish or add-on.");
            world.TableFinish = finish;
            world.TableAddOns = addOns;
            return world;
        }

        private static World ReadV34(BinaryReader r)
        {
            var world = ReadV31(r);
            world.BackWallLiving = ReadFlag(r);
            world.Economy.LivingWallOwned = ReadFlag(r);
            return world;
        }

        private static World ReadV35(BinaryReader r)
        {
            var world = ReadV34(r);
            byte count = r.ReadByte();
            if (count < 1 || count > TankLooks.MaxWallSections) throw new SaveFormatException("Damaged save: bad number of back wall sections.");
            world.BackWallSections = count;
            for (int i = 1; i < TankLooks.MaxWallSections; i++)
            {
                byte wall = r.ReadByte();
                if (wall >= TankLooks.BackWalls.Length) throw new SaveFormatException("Damaged save: unknown back wall.");
                world.SectionWalls[i] = wall;
            }
            for (int i = 1; i < TankLooks.MaxWallSections; i++)
            {
                byte height = r.ReadByte();
                if (height < TankLooks.MinBackWallHeight || height > TankLooks.MaxBackWallHeight) throw new SaveFormatException("Damaged save: bad back wall height.");
                world.SectionHeights[i] = height;
            }
            world.Economy.WallSectionsOwned = ReadFlag(r);
            return world;
        }

        private static World ReadV36(BinaryReader r)
        {
            var world = ReadV35(r);
            world.LoadWallSculpt(ReadWallSculpt(r, "Damaged save: bad wall shaping."));
            world.Economy.WallSculptOwned = ReadFlag(r);
            return world;
        }

        private static World ReadV37(BinaryReader r)
        {
            var world = ReadV36(r);
            byte sides = r.ReadByte();
            if (sides > TankLooks.SideWallBoth) throw new SaveFormatException("Damaged save: unknown side walls.");
            world.SideWalls = sides;
            world.Economy.SideWallsOwned = ReadFlag(r);
            return world;
        }

        /// <summary>Version 79: everything in version 73, then the tank's shape and the height of its glass.</summary>
        private static World ReadV79(BinaryReader r)
        {
            var world = ReadV73(r);
            bool round = ReadFlag(r);
            if (round && Math.Abs(world.HalfSizeX - world.HalfSizeZ) > 1e-3f) throw new SaveFormatException("Damaged save: a round tank that is not round.");
            world.Terrain.Round = round;
            world.Glass = r.ReadByte();
            if (world.Glass >= TankLooks.GlassHeights.Length) throw new SaveFormatException("Damaged save: unknown glass.");
            world.Economy.RoundOwned = ReadFlag(r);
            world.Economy.TallGlassOwned = ReadFlag(r);
            return world;
        }

        private static World ReadV40(BinaryReader r)
        {
            var world = ReadV37(r);
            byte bow = r.ReadByte();
            if (bow >= TankLooks.BowNames.Length) throw new SaveFormatException("Damaged save: unknown front glass.");
            world.Bowfront = bow;
            world.Economy.BowfrontOwned = ReadFlag(r);
            return world;
        }

        /// <summary>Saves before version 38 cannot hold the wall features: one there means the save is damaged.</summary>
        private static World NoWallFeatures(World world) => OnlyPartsBefore(world, PartKind.WallWaterfall);

        /// <summary>Saves before version 39 cannot hold the ancient landmarks: one there means the save is damaged (older ones are already checked by <see cref="NoWallFeatures"/>).</summary>
        private static World NoLandmarks(World world) => OnlyPartsBefore(world, PartKind.Pyramid);

        /// <summary>Saves before version 41 cannot hold the Japanese garden pieces: one there means the save is damaged.</summary>
        private static World NoJapaneseGarden(World world) => OnlyPartsBefore(world, PartKind.Pagoda);

        /// <summary>Saves before version 42 cannot hold the Chinese garden pieces: one there means the save is damaged.</summary>
        private static World NoChineseGarden(World world) => OnlyPartsBefore(world, PartKind.Pavilion);

        /// <summary>Saves before version 43 cannot hold the old churches: one there means the save is damaged.</summary>
        private static World NoOldChurches(World world) => OnlyPartsBefore(world, PartKind.GothicChapel);

        /// <summary>Saves before version 44 cannot hold the famous landmarks: one there means the save is damaged.</summary>
        private static World NoFamousLandmarks(World world) => OnlyPartsBefore(world, PartKind.LeaningTower);

        /// <summary>Saves before version 45 cannot hold the Nordic lands pieces: one there means the save is damaged.</summary>
        private static World NoNordicLands(World world) => OnlyPartsBefore(world, PartKind.StaveChurch);

        /// <summary>Saves before version 46 cannot hold the Middle East and North Africa pieces: one there means the save is damaged.</summary>
        private static World NoMiddleEast(World world) => OnlyPartsBefore(world, PartKind.DomedPalace);

        private static World NoLatinAmerica(World world) => OnlyPartsBefore(world, PartKind.MissionChurch);

        private static World NoAfrica(World world) => OnlyPartsBefore(world, PartKind.StoneEnclosure);

        private static World NoSouthAsia(World world) => OnlyPartsBefore(world, PartKind.ChhatriPalace);

        private static World NoEuropePacific(World world) => OnlyPartsBefore(world, PartKind.DutchWindmill);

        private static World NoFrontierTown(World world) => OnlyPartsBefore(world, PartKind.Saloon);

        /// <summary>
        /// Version 54: everything in version 40 (the layout used up to 53), then Alternative reality:
        /// on (bool), and when on: stage (byte), leaps (int32), leap progress and the progress needed
        /// (two floats), time awakened and time of the first leap (two doubles), the first frog's id
        /// and the last leap's frog id (two int32), the last health score (byte), seconds to the next
        /// health look (float), cards seen (uint16) and the card waiting (byte).
        /// </summary>
        /// <summary>Tameness (0 to 1) as a byte.</summary>
        private static byte TameByte(float tame) => (byte)Math.Round(TerrainGrid.Clamp(tame, 0f, 1f) * 255f);

        private static void WriteTroubles(BinaryWriter w, TroubleBoard b)
        {
            w.Write(!b.Blank);
            if (b.Blank) return;
            w.Write((byte)b.Level); w.Write(b.Timer); w.Write(b.Settling);
            w.Write((byte)b.Met.Length);
            foreach (int m in b.Met) w.Write(m);
            w.Write(b.Handled); w.Write(b.Stars); w.Write(b.Points);
            w.Write((byte)b.LastKind); w.Write((sbyte)b.LastScore);
            w.Write(b.Here);
            if (!b.Here) return;
            w.Write((byte)b.Kind); w.Write(b.Running); w.Write(b.Left); w.Write(b.Plan); w.Write(b.Paid); w.Write(b.PricePaid);
            foreach (var n in b.Needs) { w.Write((byte)n.Check); w.Write(n.Target); }
            w.Write(b.Ready); w.Write(b.ComfortSum); w.Write(b.Seconds);
        }

        private static SaveFormatException BadTrouble() => new SaveFormatException("Damaged save: bad trouble.");

        /// <summary>Version 68: everything in version 67, then trouble (see <see cref="TroubleBoard"/>).</summary>
        private static World ReadV68(BinaryReader r)
        {
            var world = ReadV67(r);
            if (!r.ReadBoolean()) return world;
            var b = world.Troubles;
            byte level = r.ReadByte();
            if (level > (byte)TroubleLevel.Wild) throw BadTrouble();
            b.Restore((TroubleLevel)level);
            b.Timer = ReadFinite(r); b.Settling = ReadFinite(r);
            if (r.ReadByte() != TroubleBoard.Kinds) throw BadTrouble();
            for (int k = 0; k < TroubleBoard.Kinds; k++) if ((b.Met[k] = r.ReadInt32()) < 0) throw BadTrouble();
            b.Handled = r.ReadInt32(); b.Stars = r.ReadInt32(); b.Points = r.ReadInt32();
            b.LastKind = (TroubleKind)r.ReadByte(); b.LastScore = r.ReadSByte();
            if (b.Handled < 0 || b.Stars < 0 || b.Points < 0 || (int)b.LastKind >= TroubleBoard.Kinds || b.LastScore < -1 || b.LastScore > 100) throw BadTrouble();
            world.Goals.CountBonus(world);
            b.Here = r.ReadBoolean();
            if (!b.Here) return world;
            b.Kind = (TroubleKind)r.ReadByte(); b.Running = r.ReadBoolean(); b.Left = ReadFinite(r);
            b.Plan = r.ReadByte(); b.Paid = r.ReadBoolean(); b.PricePaid = ReadFinite(r);
            if ((int)b.Kind >= TroubleBoard.Kinds || b.Plan >= TroubleBoard.PlansEach || b.PricePaid < 0f || level == 0) throw BadTrouble();
            for (int k = 0; k < TroubleBoard.NeedsEach; k++)
            {
                b.Needs[k] = new TroubleNeed { Check = (TroubleCheck)r.ReadByte(), Target = r.ReadInt32() };
                if ((int)b.Needs[k].Check >= TroubleBoard.Checks || b.Needs[k].Target < 1) throw BadTrouble();
            }
            b.Ready = ReadFinite(r); b.ComfortSum = ReadFinite(r); b.Seconds = ReadFinite(r);
            if (b.Seconds < 0f) throw BadTrouble();
            return world;
        }

        private static void WriteDerby(BinaryWriter w, DerbyBoard b)
        {
            w.Write(!b.Blank);
            if (b.Blank) return;
            w.Write((byte)b.CupsWon); w.Write(b.GrudgesWon); w.Write(b.Races); w.Write(b.Points);
            w.Write((ushort)b.Frogs.Count);
            foreach (var f in b.Frogs)
            {
                w.Write(f.Id); w.Write((sbyte)f.Focus); w.Write(f.Races); w.Write(f.Wins);
                foreach (float s in f.Learnt) w.Write(s);
            }
        }

        private static SaveFormatException BadDerby() => new SaveFormatException("Damaged save: bad derby.");

        /// <summary>Version 69: everything in version 68, then the frog derby (see <see cref="DerbyBoard"/>).</summary>
        private static World ReadV69(BinaryReader r)
        {
            var world = ReadV68(r);
            if (!r.ReadBoolean()) return world;
            var b = world.Derby;
            b.CupsWon = r.ReadByte(); b.GrudgesWon = r.ReadInt32(); b.Races = r.ReadInt32(); b.Points = r.ReadInt32();
            if (b.CupsWon > DerbyBoard.Cups.Length || b.GrudgesWon < 0 || (b.GrudgesWon > 0 && !b.Grudge) || b.Races < 0 || b.Points < 0) throw BadDerby();
            int n = r.ReadUInt16();
            for (int k = 0; k < n; k++)
            {
                var f = new DerbyFrog { Id = r.ReadInt32(), Focus = r.ReadSByte(), Races = r.ReadInt32(), Wins = r.ReadInt32() };
                if (f.Id <= 0 || b.Find(f.Id) != null || f.Focus < -1 || f.Focus >= DerbyBoard.Skills || f.Races < 0 || f.Wins < 0 || f.Wins > f.Races) throw BadDerby();
                for (int s = 0; s < DerbyBoard.Skills; s++) if ((f.Learnt[s] = ReadFinite(r)) < 0f) throw BadDerby();
                if (f.Total > DerbyBoard.MaxLearnt + 0.01f) throw BadDerby();
                b.Frogs.Add(f);
            }
            world.Goals.CountBonus(world);
            return world;
        }

        private static void WriteFactions(BinaryWriter w, FactionState s)
        {
            w.Write(!s.Blank);
            if (s.Blank) return;
            w.Write(s.NextId); w.Write(s.NextMeeting); w.Write(s.TalkTimer);
            w.Write(s.Meetings); w.Write(s.Settled); w.Write(s.Points);
            w.Write((byte)s.All.Count);
            foreach (var f in s.All)
            {
                w.Write(f.Id); w.Write(f.Species); w.Write(f.Known);
                if (!f.Known) continue;
                w.Write(f.Name); w.Write(f.Hue); w.Write((byte)f.Value);
                w.Write(f.X); w.Write(f.Z); w.Write(f.Reach); w.Write(f.Leader);
            }
            w.Write(s.FamilyOf.Count);
            foreach (var kv in s.FamilyOf) { w.Write(kv.Key); w.Write(kv.Value); }
            w.Write((byte)s.Bonds.Count);
            foreach (var b in s.Bonds)
            {
                w.Write(b.A); w.Write(b.B); w.Write(b.Standing);
                w.Write((byte)((b.Feud ? 1 : 0) | (b.Allied ? 2 : 0) | (b.WereAllies ? 4 : 0)));
                w.Write(b.Met);
            }
            var m = s.Meeting;
            w.Write(m != null);
            if (m == null) return;
            w.Write((byte)m.Kind); w.Write((byte)m.Talk); w.Write(m.Paid); w.Write(m.A); w.Write(m.B);
            foreach (var side in new[] { m.FromA, m.FromB })
            {
                w.Write((byte)side.Count);
                foreach (int id in side) w.Write(id);
            }
            w.Write(m.X); w.Write(m.Z); w.Write(m.Done); w.Write(m.Left);
        }

        private static SaveFormatException BadFactions() => new SaveFormatException("Damaged save: bad factions.");

        /// <summary>Version 70: everything in version 69, then factions (see <see cref="FactionState"/>).</summary>
        private static World ReadV70(BinaryReader r)
        {
            var world = ReadV69(r);
            if (!r.ReadBoolean()) return world;
            var s = world.Factions;
            s.NextId = r.ReadInt32(); s.NextMeeting = ReadFinite(r); s.TalkTimer = ReadFinite(r);
            s.Meetings = r.ReadInt32(); s.Settled = r.ReadInt32(); s.Points = r.ReadInt32();
            int families = r.ReadByte();
            if (s.NextId < 1 || s.Meetings < 0 || s.Settled < 0 || s.Points < 0 || families > FactionState.MaxFactions) throw BadFactions();
            for (int k = 0; k < families; k++)
            {
                var f = new Faction { Id = r.ReadInt32(), Species = r.ReadByte(), Known = r.ReadBoolean() };
                if (f.Id < 1 || f.Id >= s.NextId || s.Find(f.Id) != null || f.Species >= SpeciesCatalog.Frogs.Length) throw BadFactions();
                if (f.Known)
                {
                    f.Name = r.ReadString(); f.Hue = ReadFinite(r); f.Value = (FactionValue)r.ReadByte();
                    f.X = ReadFinite(r); f.Z = ReadFinite(r); f.Reach = ReadFinite(r); f.Leader = r.ReadInt32();
                    if (f.Name.Length == 0 || f.Name.Length > FactionState.MaxNameLength || f.Hue < 0f || f.Hue > 1f || f.Value > FactionValue.Strength
                        || f.Reach < 0.5f || f.Reach > 1.5f || Math.Abs(f.X) > world.HalfSizeX || Math.Abs(f.Z) > world.HalfSizeZ) throw BadFactions();
                }
                s.All.Add(f);
            }
            int members = r.ReadInt32();
            if (members < 0 || members > 100000) throw BadFactions();
            for (int k = 0; k < members; k++)
            {
                int frog = r.ReadInt32(), family = r.ReadInt32();
                if (s.FamilyOf.ContainsKey(frog) || s.Find(family) == null) throw BadFactions();
                s.FamilyOf[frog] = family;
            }
            int bonds = r.ReadByte();
            for (int k = 0; k < bonds; k++)
            {
                var b = new FactionBond { A = r.ReadInt32(), B = r.ReadInt32(), Standing = ReadFinite(r) };
                byte bits = r.ReadByte();
                b.Feud = (bits & 1) != 0; b.Allied = (bits & 2) != 0; b.WereAllies = (bits & 4) != 0;
                b.Met = r.ReadInt32();
                if (bits > 7 || (b.Feud && b.Allied) || b.A >= b.B || s.Find(b.A) == null || s.Find(b.B) == null || Math.Abs(b.Standing) > 100f || b.Met < 0
                    || s.Bonds.Exists(o => o.A == b.A && o.B == b.B)) throw BadFactions();
                s.Bonds.Add(b);
            }
            if (r.ReadBoolean())
            {
                var m = new FactionMeeting { Kind = (MeetingKind)r.ReadByte(), Talk = (TalkKind)r.ReadByte(), Paid = ReadFinite(r), A = r.ReadInt32(), B = r.ReadInt32() };
                foreach (var side in new[] { m.FromA, m.FromB })
                {
                    int n = r.ReadByte();
                    if (n > FactionState.DelegatesEach) throw BadFactions();
                    for (int k = 0; k < n; k++) side.Add(r.ReadInt32());
                }
                m.X = ReadFinite(r); m.Z = ReadFinite(r); m.Done = ReadFinite(r); m.Left = ReadFinite(r);
                if (m.Kind > MeetingKind.Talks || m.Talk > TalkKind.Games || m.Paid < 0f || m.A == m.B || s.Find(m.A) == null || s.Find(m.B) == null) throw BadFactions();
                s.Meeting = m;
            }
            s.Recount(world);
            world.Goals.CountBonus(world);
            return world;
        }

        private static void WriteLanguage(BinaryWriter w, LanguageState s)
        {
            w.Write(!s.Blank);
            if (s.Blank) return;
            w.Write(s.Learned); w.Write(s.WorkedOut); w.Write(s.Points);
            w.Write(s.PuzzleTimer); w.Write(s.SpeakTimer); w.Write(s.SayTimer);
            w.Write((byte)s.Tongues.Count);
            foreach (var t in s.Tongues)
            {
                w.Write(t.Faction);
                w.Write(t.Known);
                for (int m = 0; m < LanguageState.Meanings; m++) { w.Write(t.Words[m]); w.Write(t.Heard[m]); }
            }
            var p = s.Puzzle;
            w.Write(p != null);
            if (p == null) return;
            w.Write(p.Faction); w.Write((byte)p.Word); w.Write((byte)p.Topic);
            foreach (var o in p.Options) w.Write((byte)o);
        }

        private static void ReadLanguage(BinaryReader r, World world)
        {
            if (!r.ReadBoolean()) return;
            var s = world.Language;
            s.Learned = r.ReadInt32(); s.WorkedOut = r.ReadInt32(); s.Points = r.ReadInt32();
            s.PuzzleTimer = ReadFinite(r); s.SpeakTimer = ReadFinite(r); s.SayTimer = ReadFinite(r);
            int tongues = r.ReadByte();
            if (s.Learned < 0 || s.WorkedOut < 0 || s.Points < 0 || tongues > FactionState.MaxFactions) throw BadLater("language");
            for (int k = 0; k < tongues; k++)
            {
                var t = new Tongue { Faction = r.ReadInt32(), Known = r.ReadUInt32() };
                if (s.Of(t.Faction) != null || t.Known >> LanguageState.Meanings != 0) throw BadLater("language");
                for (int m = 0; m < LanguageState.Meanings; m++)
                {
                    t.Words[m] = r.ReadString();
                    t.Heard[m] = r.ReadByte();
                    if (t.Words[m].Length == 0 || t.Words[m].Length > 40 || t.Heard[m] > LanguageState.HearsToLearn) throw BadLater("language");
                }
                s.Tongues.Add(t);
            }
            if (!r.ReadBoolean()) return;
            var p = new WordPuzzle { Faction = r.ReadInt32(), Word = (Meaning)r.ReadByte(), Topic = (Topic)r.ReadByte() };
            bool answer = false;
            for (int k = 0; k < p.Options.Length; k++)
            {
                p.Options[k] = (Meaning)r.ReadByte();
                answer |= p.Options[k] == p.Word;
                if (p.Options[k] > Meaning.Fear) throw BadLater("language");
            }
            if (!answer || p.Topic > Topic.Family || s.Of(p.Faction) == null) throw BadLater("language");
            s.Puzzle = p;
        }

        private static void WriteTech(BinaryWriter w, TechState s)
        {
            w.Write(!s.Blank);
            if (s.Blank) return;
            w.Write(s.Invented);
            for (int k = 0; k < TechState.Inventions; k++) { w.Write(s.Done[k]); w.Write(s.Inventor[k]); }
            w.Write((ushort)s.Built.Count);
            foreach (var b in s.Built) { w.Write(b.PartId); w.Write(b.Faction); }
            w.Write(s.Want); w.Write(s.Copies); w.Write(s.SpotSet); w.Write(s.SpotX); w.Write(s.SpotZ);
            w.Write(s.NextProject); w.Write(s.HandTimer); w.Write(s.UprightTimer); w.Write(s.Points);
            var p = s.Project;
            w.Write(p != null);
            if (p == null) return;
            w.Write((byte)p.What); w.Write(p.Faction); w.Write(p.X); w.Write(p.Z); w.Write(p.Rotation); w.Write(p.Left);
            w.Write((byte)p.Builders.Count);
            foreach (int id in p.Builders) w.Write(id);
        }

        private static void ReadTech(BinaryReader r, World world)
        {
            if (!r.ReadBoolean()) return;
            var s = world.Tech;
            s.Invented = r.ReadUInt16();
            if (s.Invented >> TechState.Inventions != 0) throw BadLater("inventions");
            for (int k = 0; k < TechState.Inventions; k++)
            {
                s.Done[k] = ReadFinite(r);
                s.Inventor[k] = r.ReadInt32();
                if (s.Done[k] < 0f) throw BadLater("inventions");
            }
            int built = r.ReadUInt16();
            for (int k = 0; k < built; k++)
            {
                var b = new FrogBuilding { PartId = r.ReadInt32(), Faction = r.ReadInt32() };
                var part = world.Parts.Find(b.PartId);
                if (part != null && !TechState.IsFrogBuilt(part.Kind)) throw BadLater("inventions");
                s.Built.Add(b);
            }
            s.Want = r.ReadByte(); s.Copies = r.ReadBoolean(); s.SpotSet = r.ReadBoolean(); s.SpotX = ReadFinite(r); s.SpotZ = ReadFinite(r);
            s.NextProject = ReadFinite(r); s.HandTimer = ReadFinite(r); s.UprightTimer = ReadFinite(r); s.Points = r.ReadInt32();
            if (s.Want > TechState.Inventions || s.Points < 0 || Math.Abs(s.SpotX) > world.HalfSizeX || Math.Abs(s.SpotZ) > world.HalfSizeZ) throw BadLater("inventions");
            if (!r.ReadBoolean()) return;
            var p = new TechProject { What = (Invention)r.ReadByte(), Faction = r.ReadInt32(), X = ReadFinite(r), Z = ReadFinite(r), Rotation = ReadFinite(r), Left = ReadFinite(r) };
            int builders = r.ReadByte();
            if (p.What > Invention.DreamStone || builders == 0 || builders > TechState.BuildersMost || Math.Abs(p.X) > world.HalfSizeX || Math.Abs(p.Z) > world.HalfSizeZ) throw BadLater("inventions");
            for (int k = 0; k < builders; k++) p.Builders.Add(r.ReadInt32());
            s.Project = p;
        }

        private static void WriteFuture(BinaryWriter w, FutureState s)
        {
            w.Write(!s.Blank);
            if (s.Blank) return;
            w.Write((byte)s.Offers.Count);
            foreach (var v in s.Offers) w.Write((byte)v);
            w.Write(s.Chosen); w.Write(s.StartCount); w.Write(s.Calm); w.Write(s.Left); w.Write(s.NextOffer);
            w.Write(s.Fulfilled); w.Write(s.Points);
            w.Write(s.LineFaction); w.Write((byte)s.LineMutation); w.Write(s.HushFound);
            w.Write((byte)s.Lines.Count);
            foreach (string line in s.Lines) w.Write(line);
        }

        private static void ReadFuture(BinaryReader r, World world)
        {
            if (!r.ReadBoolean()) return;
            var s = world.Future;
            int offers = r.ReadByte();
            if (offers > FutureState.OfferCount) throw BadLater("future");
            for (int k = 0; k < offers; k++)
            {
                var v = (Vision)r.ReadByte();
                if ((int)v >= FutureState.Visions || s.Offers.Contains(v)) throw BadLater("future");
                s.Offers.Add(v);
            }
            s.Chosen = r.ReadByte(); s.StartCount = r.ReadInt32(); s.Calm = ReadFinite(r); s.Left = ReadFinite(r); s.NextOffer = ReadFinite(r);
            s.Fulfilled = r.ReadInt32(); s.Points = r.ReadInt32();
            s.LineFaction = r.ReadInt32(); s.LineMutation = (Mutation)r.ReadByte(); s.HushFound = r.ReadBoolean();
            int lines = r.ReadByte();
            if (s.Chosen > FutureState.Visions || s.StartCount < 0 || s.Calm < 0f || s.Fulfilled < 0 || s.Points < 0 || s.LineFaction < 0
                || (int)s.LineMutation >= Mutations.Count || lines > FutureState.MaxLines) throw BadLater("future");
            for (int k = 0; k < lines; k++) s.Lines.Add(r.ReadString());
        }

        private static SaveFormatException BadLater(string what) => new SaveFormatException("Damaged save: bad " + what + ".");

        /// <summary>
        /// Version 71: everything in version 70, then the last three stages of Alternative reality
        /// (see <see cref="LanguageState"/>, <see cref="TechState"/> and <see cref="FutureState"/>).
        /// </summary>
        private static World ReadV71(BinaryReader r)
        {
            var world = ReadV70(r);
            ReadLanguage(r, world);
            ReadTech(r, world);
            ReadFuture(r, world);
            world.Goals.CountBonus(world);
            return world;
        }

        private static void WriteBeyond(BinaryWriter w, World world)
        {
            var s = world.Beyond;
            byte flags = (byte)((world.Awakening.KeptAs != 0 ? 1 : 0) | (s.Blank ? 0 : 2));
            w.Write(flags);
            if (world.Awakening.KeptAs != 0) w.Write(world.Awakening.KeptAs);
            if (s.Blank) return;
            w.Write((byte)s.Now); w.Write(s.Quiet); w.Write(s.Timer); w.Write(s.Hold);
            w.Write(s.Machines); w.Write(s.Forgotten);
            w.Write(s.Light.Count);
            foreach (int id in s.Light) w.Write(id);
        }

        /// <summary>
        /// Version 72: everything in version 71, then the name of the copy kept from before awakening and
        /// the last stage of Alternative reality (see <see cref="BeyondState"/>).
        /// </summary>
        private static World ReadV72(BinaryReader r)
        {
            var world = ReadV71(r);
            byte flags = r.ReadByte();
            if (flags > 3 || (flags != 0 && !world.Awakening.On)) throw BadLater("last stage");
            if ((flags & 1) != 0 && (world.Awakening.KeptAs = r.ReadUInt64()) == 0) throw BadLater("last stage");
            if ((flags & 2) == 0) return world;
            var s = world.Beyond;
            s.Now = (LettingGo)r.ReadByte(); s.Quiet = ReadFinite(r); s.Timer = ReadFinite(r); s.Hold = r.ReadBoolean();
            s.Machines = r.ReadInt32(); s.Forgotten = r.ReadByte();
            int light = r.ReadInt32();
            if (s.Now > LettingGo.Nothing || s.Machines < 0 || s.Forgotten > BeyondState.Sheds || light < 0 || light > World.MaxAgents
                || (light > 0 && s.Now == LettingGo.Machines) || (world.Awakening.Stage < AwakeningState.LastStage && s.Now != LettingGo.Machines)) throw BadLater("last stage");
            for (int k = 0; k < light; k++) if (!s.Light.Add(r.ReadInt32())) throw BadLater("last stage");
            return world;
        }

        /// <summary>Version 73: everything in version 72, then what the waiting choice card is about if it is one of stages 3 to 6.</summary>
        private static World ReadV73(BinaryReader r)
        {
            var world = ReadV72(r);
            var c = world.Moments.Pending;
            if (c == null || !c.OfLaterStage) return world;
            c.First = r.ReadInt32(); c.Second = r.ReadInt32();
            if (!c.Look(world)) world.Moments.Pending = null; // what it was about went just before the save
            return world;
        }

        private static void WriteExpeditions(BinaryWriter w, World world)
        {
            var b = world.Expeditions;
            bool any = !b.Blank || world.Economy.FoundParts != 0;
            w.Write(any);
            if (!any) return;
            w.Write(world.Economy.FoundParts);
            w.Write((byte)b.Trips.Length);
            foreach (int t in b.Trips) w.Write((ushort)t);
            w.Write(b.FindsHome); w.Write(b.HomeUnit);
            WriteFinds(w, b.Home);
            var trip = b.Out;
            w.Write(trip != null);
            if (trip == null) return;
            w.Write(trip.Place); w.Write((byte)trip.Look); w.Write(trip.Range); w.Write(trip.Stop);
            w.Write(trip.Left); w.Write(trip.Heading); w.Write(trip.Unit); w.Write(trip.Note);
            WriteFinds(w, trip.Pack);
            w.Write((byte)trip.Trails.Count);
            foreach (var t in trip.Trails) { w.Write((byte)t.Kind); w.Write(t.Rarity); }
        }

        private static void WriteFinds(BinaryWriter w, System.Collections.Generic.List<Find> finds)
        {
            w.Write((byte)finds.Count);
            foreach (var f in finds) { w.Write((byte)f.Kind); w.Write(f.Rarity); w.Write(f.Place); w.Write(f.Species); w.Write((byte)f.Sex); }
        }

        private static SaveFormatException BadExpedition() => new SaveFormatException("Damaged save: bad expedition.");

        /// <summary>Version 67: everything in version 65, then expeditions (see <see cref="ExpeditionBoard"/>).</summary>
        private static World ReadV67(BinaryReader r)
        {
            var world = ReadV65(r);
            if (!r.ReadBoolean()) return world;
            var b = world.Expeditions;
            int places = ExpeditionBoard.Places.Length;
            world.Economy.FoundParts = r.ReadUInt16();
            if (world.Economy.FoundParts >> (ExpeditionBoard.LastFind - ExpeditionBoard.FirstFind + 1) != 0) throw BadExpedition();
            if (r.ReadByte() != places) throw BadExpedition();
            for (int k = 0; k < places; k++) b.Trips[k] = r.ReadUInt16();
            b.FindsHome = r.ReadInt32(); b.HomeUnit = ReadFinite(r);
            if (b.FindsHome < 0 || b.HomeUnit < 0f) throw BadExpedition();
            ReadFinds(r, b.Home);
            world.Goals.CountBonus(world);
            if (!r.ReadBoolean()) return world;
            var trip = new Trip { Place = r.ReadByte(), Look = (FindKind)r.ReadByte(), Range = r.ReadByte(), Stop = r.ReadByte() };
            if (trip.Place >= places || trip.Look > FindKind.Curio || trip.Range >= ExpeditionBoard.Stops.Length) throw BadExpedition();
            trip.Left = ReadFinite(r); trip.Heading = r.ReadBoolean(); trip.Unit = ReadFinite(r); trip.Note = r.ReadString();
            int stops = ExpeditionBoard.Stops[trip.Range];
            if (trip.Stop > stops || (!trip.Heading && trip.Stop == stops) || trip.Left < 0f || trip.Unit < 0f || trip.Note.Length > ExpeditionBoard.MaxNote) throw BadExpedition();
            ReadFinds(r, trip.Pack);
            int trails = r.ReadByte();
            if (trails != 0 && (trails != 2 || trip.Heading)) throw BadExpedition();
            for (int k = 0; k < trails; k++)
            {
                var t = new Trail { Kind = (FindKind)r.ReadByte(), Rarity = r.ReadByte() };
                if (t.Kind > FindKind.Curio || t.Rarity > 2) throw BadExpedition();
                trip.Trails.Add(t);
            }
            b.Out = trip;
            return world;
        }

        private static void ReadFinds(BinaryReader r, System.Collections.Generic.List<Find> finds)
        {
            int n = r.ReadByte();
            if (n > ExpeditionBoard.Stops[ExpeditionBoard.Stops.Length - 1]) throw BadExpedition();
            for (int k = 0; k < n; k++)
            {
                var f = new Find { Kind = (FindKind)r.ReadByte(), Rarity = r.ReadByte(), Place = r.ReadByte(), Species = r.ReadByte(), Sex = (Sex)r.ReadByte() };
                if (f.Kind > FindKind.Curio || f.Rarity > 2 || f.Place >= ExpeditionBoard.Places.Length
                    || f.Species >= SpeciesCatalog.Frogs.Length || f.Sex > Sex.Male) throw BadExpedition();
                finds.Add(f);
            }
        }

        private static void WriteCommissions(BinaryWriter w, CommissionBoard b)
        {
            w.Write(!b.Blank);
            if (b.Blank) return;
            w.Write(b.Finished); w.Write(b.Stars); w.Write(b.Points);
            w.Write((byte)b.Past.Count);
            foreach (var p in b.Past) { w.Write(p.Client); w.Write(p.Size); w.Write(p.Stars); }
            w.Write((byte)b.Offers.Count);
            foreach (var c in b.Offers) WriteBrief(w, c);
            w.Write(b.Active != null);
            if (b.Active == null) return;
            var a = b.Active;
            WriteBrief(w, a);
            w.Write(a.SincePart);
            w.Write(a.LastScore); w.Write(a.BestScore);
            w.Write(a.OpenUntil); w.Write(a.NextOpening);
            w.Write((byte)a.Act);
            w.Write(a.Guests); w.Write(a.Seconds);
        }

        private static void WriteCulture(BinaryWriter w, CultureState c)
        {
            w.Write(!c.Blank);
            if (c.Blank) return;
            w.Write(c.Firsts);
            w.Write(c.NextMake);
            w.Write((byte)c.Styles.Length);
            foreach (var s in c.Styles)
            {
                w.Write(s.Known);
                w.Write(s.WantForm); w.Write(s.WantColour);
                if (!s.Known) continue;
                w.Write(s.Hue); w.Write(s.Richness); w.Write(s.Made);
                foreach (float v in s.Taste) w.Write(v);
                foreach (float v in s.Dress) w.Write(v);
            }
            w.Write((byte)c.Works.Count);
            foreach (var a in c.Works) { w.Write(a.PartId); w.Write(a.Maker); w.Write(a.Species); w.Write(a.Hue); w.Write(a.Kept); }
            w.Write(c.Dressed.Count);
            foreach (var kv in c.Dressed)
            {
                w.Write(kv.Key); w.Write((byte)kv.Value.Wear); w.Write(kv.Value.Hue);
                w.Write(kv.Value.R); w.Write(kv.Value.G); w.Write(kv.Value.B);
            }
            w.Write(c.Order != null);
            if (c.Order != null)
            {
                var o = c.Order;
                w.Write(o.Frog); w.Write((byte)o.Wear); w.Write((byte)o.Form); w.Write(o.Size); w.Write(o.Colour); w.Write(o.X); w.Write(o.Z);
            }
            w.Write(c.Job != null);
            if (c.Job != null)
            {
                var j = c.Job;
                w.Write(j.Frog); w.Write((byte)j.Wear); w.Write((byte)j.Form); w.Write(j.Scale); w.Write(j.Rotation);
                w.Write(j.X); w.Write(j.Z); w.Write(j.StandX); w.Write(j.StandZ); w.Write(j.Done); w.Write(j.Left);
                w.Write(j.Ordered); w.Write(j.Colour);
            }
            foreach (byte t in c.Offers) w.Write(t);
            w.Write(c.Shows); w.Write(c.ShowStars); w.Write(c.Points); w.Write(c.Cooldown);
            w.Write((byte)c.Lineup.Count);
            if (!c.ShowOn) return;
            foreach (int id in c.Lineup) w.Write(id);
            w.Write((byte)c.Theme); w.Write(c.ShowX); w.Write(c.ShowZ); w.Write(c.ShowLeft); w.Write(c.InPlace);
        }

        private static SaveFormatException BadCulture() => new SaveFormatException("Damaged save: bad frog culture.");

        private static float ReadShare(BinaryReader r)
        {
            float v = ReadFinite(r);
            if (v < 0f || v > 1f) throw BadCulture();
            return v;
        }

        /// <summary>Version 65: everything in version 64, then culture (see <see cref="CultureState"/>).</summary>
        private static World ReadV65(BinaryReader r)
        {
            var world = ReadV64(r);
            if (!r.ReadBoolean()) return world;
            var c = world.Culture;
            c.Firsts = r.ReadUInt16();
            c.NextMake = ReadFinite(r);
            int styles = r.ReadByte();
            if (styles > c.Styles.Length) throw BadCulture();
            for (int k = 0; k < styles; k++)
            {
                var s = c.Styles[k];
                s.Known = r.ReadBoolean();
                s.WantForm = r.ReadByte(); s.WantColour = r.ReadByte();
                if (s.WantForm > CultureState.Forms || s.WantColour > CultureState.ColourNames.Length) throw BadCulture();
                if (!s.Known) continue;
                s.Hue = ReadShare(r); s.Richness = ReadShare(r); s.Made = r.ReadInt32();
                if (s.Made < 0) throw BadCulture();
                for (int f = 0; f < CultureState.Forms; f++) s.Taste[f] = ReadShare(r);
                for (int f = 0; f < CultureState.Wearables; f++) s.Dress[f] = ReadShare(r);
            }
            int works = r.ReadByte();
            if (works > CultureState.MaxWorks) throw BadCulture();
            for (int k = 0; k < works; k++)
            {
                var a = new ArtWork { PartId = r.ReadInt32(), Maker = r.ReadInt32(), Species = r.ReadByte(), Hue = ReadShare(r), Kept = r.ReadBoolean() };
                if (a.Species >= c.Styles.Length) throw BadCulture();
                c.Works.Add(a);
            }
            int dressed = r.ReadInt32();
            if (dressed < 0 || dressed > 100000) throw BadCulture();
            for (int k = 0; k < dressed; k++)
            {
                int id = r.ReadInt32();
                byte wear = r.ReadByte();
                if (wear == 0 || wear > CultureState.Wearables || c.Dressed.ContainsKey(id)) throw BadCulture();
                c.Dressed[id] = new Outfit { Wear = (Wearable)wear, Hue = ReadShare(r), R = r.ReadByte(), G = r.ReadByte(), B = r.ReadByte() };
            }
            if (r.ReadBoolean())
            {
                int frog = r.ReadInt32();
                byte wear = r.ReadByte(), form = r.ReadByte(), size = r.ReadByte(), colour = r.ReadByte();
                if (wear > CultureState.Wearables || (frog != 0) != (wear != 0) || form >= CultureState.Forms || size >= CultureState.SizeScale.Length
                    || colour > CultureState.ColourNames.Length) throw BadCulture();
                c.Order = new ArtOrder { Frog = frog, Wear = (Wearable)wear, Form = (ArtForm)form, Size = size, Colour = colour, X = ReadFinite(r), Z = ReadFinite(r) };
            }
            if (r.ReadBoolean())
            {
                int frog = r.ReadInt32();
                byte wear = r.ReadByte(), form = r.ReadByte();
                var j = new ArtJob
                {
                    Frog = frog, Wear = (Wearable)wear, Form = (ArtForm)form, Scale = ReadFinite(r), Rotation = ReadFinite(r),
                    X = ReadFinite(r), Z = ReadFinite(r), StandX = ReadFinite(r), StandZ = ReadFinite(r), Done = ReadFinite(r), Left = ReadFinite(r),
                    Ordered = r.ReadBoolean(), Colour = r.ReadByte(),
                };
                if (wear > CultureState.Wearables || form >= CultureState.Forms || j.Colour > CultureState.ColourNames.Length || (j.Ordered && c.Order == null)) throw BadCulture();
                c.Job = j;
            }
            for (int k = 0; k < c.Offers.Length; k++)
                if ((c.Offers[k] = r.ReadByte()) >= CultureState.Themes) throw BadCulture();
            c.Shows = r.ReadInt32(); c.ShowStars = r.ReadInt32(); c.Points = r.ReadInt32(); c.Cooldown = ReadFinite(r);
            if (c.Shows < 0 || c.ShowStars < 0 || c.Points < 0) throw BadCulture();
            world.Goals.CountBonus(world);
            int models = r.ReadByte();
            if (models != 0 && models != CultureState.Models) throw BadCulture();
            if (models == 0) return world;
            for (int k = 0; k < models; k++) c.Lineup.Add(r.ReadInt32());
            byte theme = r.ReadByte();
            if (theme >= CultureState.Themes) throw BadCulture();
            c.Theme = (ShowTheme)theme;
            c.ShowX = ReadFinite(r); c.ShowZ = ReadFinite(r); c.ShowLeft = ReadFinite(r); c.InPlace = ReadFinite(r);
            return world;
        }

        private static void WriteBrief(BinaryWriter w, Commission c)
        {
            w.Write(c.Client); w.Write(c.Size);
            w.Write((byte)c.Brief.Count);
            foreach (var line in c.Brief) { w.Write((byte)line.Need); w.Write(line.A); w.Write(line.Target); }
        }

        /// <summary>Version 64: everything in version 63, then the commissions (see <see cref="CommissionBoard"/>).</summary>
        private static World ReadV64(BinaryReader r)
        {
            var world = ReadV63(r);
            if (!r.ReadBoolean()) return world;
            var b = world.Commissions;
            b.Finished = r.ReadInt32(); b.Stars = r.ReadInt32(); b.Points = r.ReadInt32();
            int past = r.ReadByte();
            if (b.Finished < 0 || b.Stars < 0 || b.Points < 0 || past > CommissionBoard.MaxPast) throw BadCommission();
            world.Goals.CountBonus(world);
            for (int k = 0; k < past; k++)
            {
                var p = new PastCommission { Client = r.ReadByte(), Size = r.ReadByte(), Stars = r.ReadByte() };
                if (p.Client >= CommissionBoard.Clients.Length || p.Size > 2 || p.Stars > 3) throw BadCommission();
                b.Past.Add(p);
            }
            int offers = r.ReadByte();
            if (offers > CommissionBoard.OffersAtOnce) throw BadCommission();
            for (int k = 0; k < offers; k++) b.Offers.Add(ReadBrief(r));
            if (!r.ReadBoolean()) return world;
            var a = ReadBrief(r);
            a.SincePart = r.ReadInt32();
            a.LastScore = r.ReadInt32(); a.BestScore = r.ReadInt32();
            a.OpenUntil = r.ReadDouble(); a.NextOpening = r.ReadDouble();
            byte act = r.ReadByte();
            a.Act = (OpeningAct)act;
            a.Guests = ReadFinite(r); a.Seconds = ReadFinite(r);
            if (act > (byte)OpeningAct.QuietEvening || a.LastScore > 100 || a.BestScore > 100 || double.IsNaN(a.OpenUntil) || double.IsNaN(a.NextOpening))
                throw BadCommission();
            b.Active = a;
            return world;
        }

        private static Commission ReadBrief(BinaryReader r)
        {
            var c = new Commission { Client = r.ReadByte(), Size = r.ReadByte() };
            int lines = r.ReadByte();
            if (c.Client >= CommissionBoard.Clients.Length || c.Size > 2 || lines > 8) throw BadCommission();
            for (int k = 0; k < lines; k++)
            {
                var line = new BriefLine { Need = (BriefNeed)r.ReadByte(), A = r.ReadByte(), Target = r.ReadInt32() };
                if (!line.Fits) throw BadCommission();
                c.Brief.Add(line);
            }
            return c;
        }

        private static SaveFormatException BadCommission() => new SaveFormatException("Damaged save: bad commissions.");

        /// <summary>The goal board: a flag, and the rest only if there is something on it.</summary>
        private static void WriteGoals(BinaryWriter w, GoalBoard b)
        {
            w.Write(!b.Blank);
            if (b.Blank) return;
            for (int s = 0; s < GoalBoard.Sizes; s++)
            {
                w.Write(b.Finished[s]);
                w.Write(b.Active[s] != null);
                if (b.Active[s] != null) WriteGoal(w, b.Active[s]);
                w.Write((byte)b.Offers[s].Count);
                foreach (var g in b.Offers[s]) WriteGoal(w, g);
            }
            w.Write((byte)b.Own.Count);
            foreach (string own in b.Own) w.Write(own);
        }

        private static void WriteGoal(BinaryWriter w, TankGoal g)
        {
            w.Write((byte)g.Kind); w.Write(g.A); w.Write(g.B);
            w.Write(g.Type); w.Write(g.Target); w.Write(g.SinceId);
            w.Write(g.Progress);
        }

        /// <summary>Version 63: everything in version 62, then the goal board (see <see cref="GoalBoard"/>).</summary>
        private static World ReadV63(BinaryReader r)
        {
            var world = ReadV62(r);
            if (!r.ReadBoolean()) return world;
            var b = world.Goals;
            for (int s = 0; s < GoalBoard.Sizes; s++)
            {
                b.Finished[s] = r.ReadInt32();
                if (b.Finished[s] < 0) throw new SaveFormatException("Damaged save: bad goals.");
                if (r.ReadBoolean()) b.Active[s] = ReadGoal(r, (GoalSize)s);
                int offers = r.ReadByte();
                if (offers > GoalBoard.OffersEach) throw new SaveFormatException("Damaged save: bad goals.");
                for (int k = 0; k < offers; k++) b.Offers[s].Add(ReadGoal(r, (GoalSize)s));
            }
            int own = r.ReadByte();
            if (own > GoalBoard.MaxOwn) throw new SaveFormatException("Damaged save: bad goals.");
            for (int k = 0; k < own; k++) b.AddOwn(r.ReadString());
            return world;
        }

        private static TankGoal ReadGoal(BinaryReader r, GoalSize size)
        {
            byte kind = r.ReadByte();
            var g = new TankGoal
            {
                Kind = (TankGoalKind)kind, A = r.ReadByte(), B = r.ReadByte(),
                Type = r.ReadInt32(), Target = r.ReadInt32(), SinceId = r.ReadInt32(), Progress = ReadFinite(r),
            };
            if (kind > (byte)TankGoalKind.FinishLine || g.Size != size || g.Target < 1 || g.Progress < 0f || !g.DetailsFit)
                throw new SaveFormatException("Damaged save: bad goals.");
            return g;
        }

        /// <summary>Version 62: everything in version 61, then the frogs' dents and packed ground (see <see cref="Substrate"/>).</summary>
        private static World ReadV62(BinaryReader r)
        {
            var world = ReadV61(r);
            var t = world.Terrain;
            if (r.ReadBoolean()) ReadExactly(r, t.Dent);
            if (r.ReadBoolean()) ReadExactly(r, t.Firm);
            return world;
        }

        private static void ReadExactly(BinaryReader r, byte[] into)
        {
            byte[] got = r.ReadBytes(into.Length);
            if (got.Length != into.Length) throw new SaveFormatException("Damaged save: the ground's dents are cut short.");
            System.Array.Copy(got, into, into.Length);
        }

        /// <summary>Version 61: everything in version 60, then fruit flies and each fruit dish's rot (see <see cref="FruitFlies"/>).</summary>
        private static World ReadV61(BinaryReader r)
        {
            var world = ReadV60(r);
            var env = world.Environment;
            if (r.ReadBoolean())
                for (int i = 0; i < env.Flies.Length; i++) env.Flies[i] = TerrainGrid.Clamp(ReadFinite(r), 0f, 1f);
            FruitFlies.Recount(env);
            foreach (var part in world.Parts.All)
                if (FruitFlies.IsFruit(part.Kind)) part.Growth = r.ReadByte() / 255f;
            return world;
        }

        /// <summary>Version 60: everything in version 59, then the colour-morph and pattern genes (see <see cref="Morphs"/>).</summary>
        private static World ReadV60(BinaryReader r)
        {
            var world = ReadV59(r);
            if (!r.ReadBoolean()) return world;
            var a = world.Agents;
            for (int i = 0; i < a.Count; i++)
            {
                var g = a.Genes[i];
                ReadMorphGenes(r, ref g);
                a.Genes[i] = g;
                var mate = a.MateGenes[i];
                ReadMorphGenes(r, ref mate);
                a.MateGenes[i] = mate;
            }
            for (int k = 0; k < world.Escaped.Count; k++)
            {
                var e = world.Escaped[k];
                var g = e.Genes;
                ReadMorphGenes(r, ref g);
                e.Genes = g;
                world.Escaped[k] = e;
            }
            return world;
        }

        /// <summary>Version 59: everything in version 58, then the living soil, cell by cell (see <see cref="SoilLife"/>).</summary>
        private static World ReadV59(BinaryReader r)
        {
            var world = ReadV58(r);
            var env = world.Environment;
            if (r.ReadBoolean())
            {
                for (int i = 0; i < env.Waste.Length; i++)
                {
                    env.Waste[i] = TerrainGrid.Clamp(ReadFinite(r), 0f, 1000f);
                    env.Mold[i] = TerrainGrid.Clamp(ReadFinite(r), 0f, 1f);
                    env.Springtails[i] = TerrainGrid.Clamp(ReadFinite(r), 0f, 1f);
                    env.Isopods[i] = TerrainGrid.Clamp(ReadFinite(r), 0f, 1f);
                }
            }
            else
            {
                System.Array.Clear(env.Waste, 0, env.Waste.Length);
                System.Array.Clear(env.Mold, 0, env.Mold.Length);
            }
            env.SoilChanged();
            return world;
        }

        /// <summary>Version 58: everything in version 57, then each plant's growth, health and trouble (see <see cref="PlantLife"/>).</summary>
        private static World ReadV58(BinaryReader r)
        {
            var world = ReadV57(r);
            foreach (var part in world.Parts.All)
            {
                if (!PlantLife.IsPlant(part.Kind)) continue;
                part.Growth = r.ReadByte() / 255f;
                part.Vigor = r.ReadByte() / 255f;
                byte trouble = r.ReadByte();
                if (trouble > (byte)PlantTrouble.Scorched) throw new SaveFormatException("Damaged save: unknown plant trouble.");
                part.Trouble = (PlantTrouble)trouble;
            }
            return world;
        }

        /// <summary>Version 57: everything in version 56, then the water on the ground and the fog on the glass (see <see cref="SurfaceWater"/>).</summary>
        private static World ReadV57(BinaryReader r)
        {
            var world = ReadV56(r);
            var env = world.Environment;
            if (r.ReadBoolean())
                for (int i = 0; i < env.Wet.Length; i++) env.Wet[i] = TerrainGrid.Clamp(ReadFinite(r), 0f, SurfaceWater.Full);
            for (int k = 0; k < 4; k++) env.GlassFog[k] = TerrainGrid.Clamp(ReadFinite(r), 0f, 1f);
            return world;
        }

        /// <summary>Version 56: everything in version 55, then each agent's favourite resting spot (see <see cref="Haunts"/>).</summary>
        private static World ReadV56(BinaryReader r)
        {
            var world = ReadV55(r);
            var a = world.Agents;
            for (int i = 0; i < a.Count; i++)
            {
                if (!r.ReadBoolean()) continue;
                float x = r.ReadSingle(), z = r.ReadSingle();
                if (float.IsNaN(x) || float.IsNaN(z)) throw new SaveFormatException("Damaged save: bad favourite spot.");
                a.HasHaunt[i] = true;
                a.HauntX[i] = x;
                a.HauntZ[i] = z;
                world.Terrain.KeepInside(ref a.HauntX[i], ref a.HauntZ[i]);
            }
            return world;
        }

        /// <summary>Version 55: everything in version 54, then each agent's tameness (see <see cref="Alarm"/>).</summary>
        private static World ReadV55(BinaryReader r)
        {
            var world = ReadV54(r);
            var a = world.Agents;
            for (int i = 0; i < a.Count; i++) a.Tame[i] = r.ReadByte() / 255f;
            return world;
        }

        private static World ReadV54(BinaryReader r)
        {
            var world = ReadV40(r);
            var aw = world.Awakening;
            aw.On = r.ReadBoolean();
            if (aw.On)
            {
                aw.Stage = r.ReadByte();
                if (aw.Stage >= AwakeningState.StageNames.Length) throw new SaveFormatException("Damaged save: unknown Alternative reality stage.");
                aw.Leaps = r.ReadInt32();
                aw.Charge = ReadFinite(r);
                aw.NextLeap = ReadFinite(r);
                aw.StartTime = r.ReadDouble();
                aw.FirstLeapTime = r.ReadDouble();
                aw.FirstFrog = r.ReadInt32();
                aw.LastLeapFrog = r.ReadInt32();
                aw.Health = r.ReadByte();
                aw.HealthTimer = ReadFinite(r);
                aw.CardsSeen = r.ReadUInt16();
                aw.Pending = r.ReadByte();
                if (aw.Leaps < 0 || aw.Pending > AwakeningState.Cards.Length) throw new SaveFormatException("Damaged save: bad Alternative reality.");
            }
            else if (HasSpark(world)) throw new SaveFormatException("Damaged save: a frog with the Spark in a tank that is not awake.");
            return world;
        }

        private static float ReadFinite(BinaryReader r)
        {
            float v = r.ReadSingle();
            if (float.IsNaN(v) || float.IsInfinity(v)) throw new SaveFormatException("Damaged save: a bad number.");
            return v;
        }

        private static bool HasSpark(World world)
        {
            var a = world.Agents;
            for (int i = 0; i < a.Count; i++)
                if (a.Kind[i] == AgentKind.Frog && Mutations.Copies(a.Genes[i].Alleles, Mutation.Spark) > 0) return true;
            return false;
        }

        /// <summary>Saves before version 54 cannot hold the Spark (Alternative reality): a frog with it means the save is damaged.</summary>
        private static World NoSpark(World world)
        {
            if (HasSpark(world)) throw new SaveFormatException("Damaged save: unknown mutation.");
            return world;
        }

        private static World NoOpenRange(World world) => OnlyPartsBefore(world, PartKind.Saguaro);

        /// <summary>The theme sets' grounds and landmark requests (version 53) in an older save mean the save is damaged.</summary>
        private static World NoThemeSets(World world)
        {
            if (world.Style >= TankLooks.FirstThemeStyle) throw new SaveFormatException("Damaged save: unknown tank style.");
            foreach (var q in world.Requests.Open)
                if (q.Kind == RequestKind.Landmarks) throw new SaveFormatException("Damaged save: unknown request.");
            return world;
        }

        /// <summary>Reads wall shaping written as columns (int16) then every point (sbyte), row by row. Shared with map files.</summary>
        internal static WallSculpt ReadWallSculpt(BinaryReader r, string damaged)
        {
            int cols = r.ReadInt16();
            if (cols < WallSculpt.MinCols || cols > WallSculpt.MaxCols) throw new SaveFormatException(damaged);
            var sculpt = new WallSculpt(cols);
            byte[] data = r.ReadBytes(sculpt.Values.Length);
            if (data.Length != sculpt.Values.Length) throw new EndOfStreamException();
            for (int i = 0; i < data.Length; i++)
            {
                if (data[i] == 0x80) throw new SaveFormatException(damaged); // -128 is never written
                sculpt.Values[i] = (sbyte)data[i];
            }
            return sculpt;
        }

        /// <summary>The newer tables (from version 31) in an older save mean the save is damaged.</summary>
        /// <summary>The first room choice added in version 32 (the classroom): older saves only hold 0 to 3.</summary>
        private const int FirstNewRoom = 4;

        private static World OnlyRoomsBefore(World world, int firstNew)
        {
            if (world.Room >= firstNew) throw new SaveFormatException("Damaged save: unknown room.");
            return world;
        }

        private static World OnlyTablesBefore(World world, int firstNew)
        {
            if (world.Table >= firstNew) throw new SaveFormatException("Damaged save: unknown table.");
            return world;
        }

        private static bool ReadFlag(BinaryReader r)
        {
            byte b = r.ReadByte();
            if (b > 1) throw new SaveFormatException("Damaged save: bad back wall setting.");
            return b == 1;
        }

        /// <summary>Weathering 0..1 as a byte.</summary>
        public static byte WearByte(float wear)
        {
            if (!(wear > 0f)) return 0;
            if (wear >= 1f) return 255;
            return (byte)Math.Round(wear * 255f);
        }

        /// <summary>Version 10: everything in version 9 (which may now hold smart controllers), then cleaning and automation.</summary>
        private static World ReadV10(BinaryReader r)
        {
            var world = ReadV9(r, DeviceKind.Controller);
            float dirt = r.ReadSingle();
            if (float.IsNaN(dirt)) throw new SaveFormatException("Damaged save: bad dirt level.");
            world.Dirt = TerrainGrid.Clamp(dirt, 0f, 100f);
            world.Cleaning = ReadMode(r);
            foreach (var d in world.Devices.All)
            {
                d.Mode = ReadMode(r);
                d.Target = r.ReadSingle();
                if (float.IsNaN(d.Target)) throw new SaveFormatException("Damaged save: bad device target.");
                DeviceStore.ClampSettings(d);
            }
            return world;
        }

        private static DeviceMode ReadMode(BinaryReader r)
        {
            byte m = r.ReadByte();
            if (m > (byte)DeviceMode.Smart) throw new SaveFormatException("Damaged save: unknown automation setting.");
            return (DeviceMode)m;
        }

        /// <summary>Version 9: everything in version 8, then the style set in use and the style sets bought.</summary>
        private static World ReadV9(BinaryReader r, DeviceKind newestKind = DeviceKind.Feeder)
        {
            var world = ReadV8(r, newestKind);
            byte style = r.ReadByte();
            if (style >= TankLooks.Styles.Length) throw new SaveFormatException("Damaged save: unknown tank style.");
            world.Style = style;
            world.Economy.StylesOwned = r.ReadUInt32();
            return world;
        }

        /// <summary>Version 8: everything in version 7, then money mode (money, research, contracts).</summary>
        private static World ReadV8(BinaryReader r, DeviceKind newestKind = DeviceKind.Feeder)
        {
            var world = ReadV7(r, newestKind);
            var eco = world.Economy;
            eco.Enabled = r.ReadBoolean();
            eco.Money = r.ReadDouble();
            eco.Reputation = r.ReadSingle();
            eco.ResearchPoints = ReadCount(r, int.MaxValue);
            eco.Researched = r.ReadUInt32();
            eco.Visitors = r.ReadInt64();
            eco.Sold = ReadCount(r, int.MaxValue);
            eco.EarnedVisitors = r.ReadDouble(); eco.EarnedSales = r.ReadDouble(); eco.EarnedContracts = r.ReadDouble();
            eco.SpentPower = r.ReadDouble(); eco.SpentUpkeep = r.ReadDouble(); eco.SpentShop = r.ReadDouble();
            eco.NextContractId = r.ReadInt32();
            eco.ContractTimer = r.ReadSingle();
            eco.VisitorCarry = r.ReadSingle();
            if (double.IsNaN(eco.Money) || float.IsNaN(eco.Reputation) || eco.Visitors < 0)
                throw new SaveFormatException("Damaged save: bad money values.");
            int count = ReadCount(r, 64);
            for (int k = 0; k < count; k++)
            {
                var c = new Contract { Id = r.ReadInt32() };
                byte kind = r.ReadByte();
                if (kind > (byte)ContractKind.Morph) throw new SaveFormatException("Damaged save: unknown contract.");
                c.Kind = (ContractKind)kind;
                c.A = r.ReadByte(); c.B = r.ReadByte();
                c.Type = r.ReadInt32();
                c.Needed = r.ReadInt32(); c.Delivered = r.ReadInt32();
                c.Reward = r.ReadSingle();
                c.Deadline = r.ReadDouble();
                c.Buyer = r.ReadString();
                bool badSpecies = (c.Kind == ContractKind.Species || c.Kind == ContractKind.Hybrid || c.Kind == ContractKind.Raised)
                    && (c.A >= SpeciesCatalog.Frogs.Length || c.B >= SpeciesCatalog.Frogs.Length);
                if (badSpecies || (c.Kind == ContractKind.Mutation && c.A >= Mutations.Count) || (c.Kind == ContractKind.Morph && c.A >= Morphs.Count))
                    throw new SaveFormatException("Damaged save: bad contract.");
                eco.Contracts.Add(c);
            }
            return world;
        }

        /// <summary>Version 7: everything in version 6, then the building and decoration parts.</summary>
        private static World ReadV7(BinaryReader r, DeviceKind newestKind = DeviceKind.Feeder)
        {
            var world = ReadV6Body(r, newestKind);
            int nextId = r.ReadInt32();
            int count = ReadCount(r, PartStore.MaxParts);
            for (int k = 0; k < count; k++)
            {
                var p = new PlacedPart { Id = r.ReadInt32() };
                byte kind = r.ReadByte();
                if (kind >= Parts.All.Length) throw new SaveFormatException("Damaged save: unknown building part.");
                p.Kind = (PartKind)kind;
                p.X = r.ReadSingle(); p.Z = r.ReadSingle();
                p.Rotation = r.ReadSingle();
                p.Scale = r.ReadSingle();
                p.R = r.ReadByte(); p.G = r.ReadByte(); p.B = r.ReadByte();
                p.OnPartId = r.ReadInt32();
                if (float.IsNaN(p.X) || float.IsNaN(p.Z) || float.IsNaN(p.Rotation) || float.IsNaN(p.Scale))
                    throw new SaveFormatException("Damaged save: bad building part.");
                p.Scale = Parts.ClampScale(p.Scale);
                p.Rotation = Parts.NormaliseAngle(p.Rotation);
                world.Parts.Restore(p);
            }
            world.Parts.SetNextId(nextId);
            return world;
        }

        private static World ReadV6Body(BinaryReader r, DeviceKind newestKind = DeviceKind.Feeder)
        {
            var world = ReadV1Body(r, extendedAgents: true, lifeDetails: true, social: true, phase3: true);
            ReadTerrainEnvironmentDevices(r, world, newestKind);
            ReadEscaped(r, world, phase3: true);
            world.BreedingEnabled = r.ReadBoolean();
            world.BreedingLimit = ReadCount(r, World.MaxAgents);
            world.Rehomed = ReadCount(r, int.MaxValue);
            world.EggsCollected = ReadCount(r, int.MaxValue);
            world.MutationBoost = r.ReadBoolean();
            world.DiscoveredMutations = r.ReadUInt16();
            world.DiscoveredHybrids = r.ReadUInt64();
            int registered = ReadCount(r, 10_000);
            for (int k = 0; k < registered; k++)
            {
                var reg = new RegisteredSpecies { Type = r.ReadInt32(), Name = r.ReadString(), Time = r.ReadDouble() };
                if (Lineage.SpeciesOfType(reg.Type) >= SpeciesCatalog.Frogs.Length || Lineage.OtherOfType(reg.Type) >= SpeciesCatalog.Frogs.Length)
                    throw new SaveFormatException("Damaged save: registered species of unknown kind.");
                world.Registered.Add(reg);
            }
            return world;
        }

        /// <summary>The escaped frogs list (versions 4 and later).</summary>
        private static void ReadEscaped(BinaryReader r, World world, bool phase3 = false)
        {
            int escaped = ReadCount(r, 100_000);
            for (int k = 0; k < escaped; k++)
            {
                var e = new EscapedFrog { Id = r.ReadInt32(), Species = r.ReadByte() };
                if (e.Species >= SpeciesCatalog.Frogs.Length) throw new SaveFormatException("Damaged save: unknown frog species.");
                byte sex = r.ReadByte();
                if (sex > (byte)Sex.Male) throw new SaveFormatException("Damaged save: unknown sex.");
                e.Sex = (Sex)sex;
                e.Age = r.ReadSingle(); e.Growth = r.ReadSingle(); e.Lifespan = r.ReadSingle();
                e.MotherId = r.ReadInt32(); e.FatherId = r.ReadInt32();
                e.Genes = Genome.Read(r, phase3);
                e.Reason = r.ReadString();
                e.Time = r.ReadDouble();
                world.Escaped.Add(e);
            }
        }

        /// <summary>
        /// Frogs from saves before version 4 were all White's tree frogs with no life stage, sex,
        /// family or genes. They load as grown White's tree frogs with average genes, alternating
        /// female and male by id, and a lifespan worked out from their id (so the same file always
        /// loads the same way) that leaves them at least 20 more minutes.
        /// </summary>
        private static void GiveOldFrogsLifeDetails(World world)
        {
            var a = world.Agents;
            var sp = SpeciesCatalog.Frog;
            for (int i = 0; i < a.Count; i++)
            {
                if (a.Kind[i] != AgentKind.Frog) continue;
                a.Species[i] = sp.Id;
                a.Sex[i] = a.Id[i] % 2 == 1 ? Sex.Female : Sex.Male;
                a.Growth[i] = sp.AdultAt;
                if (a.Age[i] < sp.AdultAt) a.Age[i] = sp.AdultAt;
                float span = sp.MinLifespan + (a.Id[i] * 53 % (int)(sp.MaxLifespan - sp.MinLifespan));
                a.Lifespan[i] = Math.Max(span, a.Age[i] + 1200f);
                a.Stage[i] = sp.StageFor(a.Growth[i], a.Age[i]);
            }
        }

        /// <summary>
        /// Agents from saves before version 3 had no age or lifespan. Frogs become adults; crickets
        /// get a lifespan worked out from their id, so loading the same file always gives the same result.
        /// </summary>
        private static void GiveOldAgentsDefaults(World world)
        {
            var a = world.Agents;
            var sp = SpeciesCatalog.Insect;
            for (int i = 0; i < a.Count; i++)
            {
                if (a.Kind[i] == AgentKind.Frog) a.Age[i] = 600f;
                else a.Lifespan[i] = sp.MinLifespan + (a.Id[i] * 37 % 240);
            }
        }

        private static void ReadTerrainEnvironmentDevices(BinaryReader r, World world, DeviceKind newestKind)
        {
            var t = world.Terrain;
            int pointsX = r.ReadInt32(), pointsZ = r.ReadInt32();
            float cellSize = r.ReadSingle();
            if (pointsX != t.PointsX || pointsZ != t.PointsZ || Math.Abs(cellSize - t.CellSize) > 1e-6f)
                throw new SaveFormatException("Damaged save: terrain size does not match the tank.");
            t.WaterLevel = r.ReadSingle();
            var heights = new float[t.Height.Length];
            for (int i = 0; i < heights.Length; i++)
            {
                float h = r.ReadSingle();
                if (float.IsNaN(h)) throw new SaveFormatException("Damaged save: bad terrain height.");
                heights[i] = TerrainGrid.Clamp(h, TerrainGrid.MinHeight, TerrainGrid.MaxHeight);
            }
            var layers = new GroundLayer[t.Layer.Length];
            for (int i = 0; i < layers.Length; i++)
            {
                byte b = r.ReadByte();
                if (b > (byte)GroundLayer.Rock) throw new SaveFormatException("Damaged save: unknown ground layer.");
                layers[i] = (GroundLayer)b;
            }
            t.CopyFrom(heights, layers);

            var env = world.Environment;
            env.AmbientTemperature = r.ReadSingle();
            env.AmbientHumidity = r.ReadSingle();
            int cellsX = r.ReadInt32(), cellsZ = r.ReadInt32();
            if (cellsX != env.CellsX || cellsZ != env.CellsZ)
                throw new SaveFormatException("Damaged save: environment grid does not match the tank.");
            for (int i = 0; i < env.Temperature.Length; i++) env.Temperature[i] = r.ReadSingle();
            for (int i = 0; i < env.Humidity.Length; i++) env.Humidity[i] = r.ReadSingle();
            env.InvalidateTerrainCache();

            int nextDeviceId = r.ReadInt32();
            int deviceCount = ReadCount(r, 10_000);
            for (int i = 0; i < deviceCount; i++)
            {
                var d = new Device { Id = r.ReadInt32() };
                byte kind = r.ReadByte();
                if (kind > (byte)newestKind) throw new SaveFormatException("Damaged save: unknown device type.");
                d.Kind = (DeviceKind)kind;
                d.X = r.ReadSingle(); d.Z = r.ReadSingle();
                d.Enabled = r.ReadBoolean();
                d.Setting = r.ReadSingle(); d.Setting2 = r.ReadSingle();
                d.Supply = r.ReadSingle(); d.Timer = r.ReadSingle();
                d.Active = r.ReadBoolean();
                // Saves before version 10 had no automation: Basic, with the usual targets ready for later.
                d.Target = d.Kind == DeviceKind.Mister ? 75f : d.Kind == DeviceKind.Feeder ? 2f : 0f;
                world.Devices.Restore(d);
            }
            world.Devices.SetNextId(nextDeviceId);
        }

        /// <summary>
        /// The version 1 body. Version 2 starts with exactly the same bytes; version 3 adds extra
        /// fields to the end of each agent's record.
        /// </summary>
        private static World ReadV1Body(BinaryReader r, bool extendedAgents, bool lifeDetails = false, bool social = false, bool phase3 = false)
        {
            ulong seed = r.ReadUInt64();
            float halfX = r.ReadSingle();
            float halfZ = r.ReadSingle();
            var world = new World(seed, halfX, halfZ) { SimTime = r.ReadDouble() };

            int streamCount = ReadCount(r, 10_000);
            for (int s = 0; s < streamCount; s++)
            {
                string name = r.ReadString();
                ulong state = r.ReadUInt64();
                ulong inc = r.ReadUInt64();
                if ((inc & 1UL) == 0UL) throw new SaveFormatException("Damaged random stream in save.");
                world.Random.Restore(name, SeededRandom.FromState(state, inc));
            }

            var a = world.Agents;
            int nextId = r.ReadInt32();
            int count = ReadCount(r, 1_000_000);
            for (int i = 0; i < count; i++)
            {
                int id = r.ReadInt32();
                var kind = (AgentKind)r.ReadByte();
                int idx = a.Add(kind, r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                a.Id[idx] = id;
                a.VelX[idx] = r.ReadSingle(); a.VelZ[idx] = r.ReadSingle();
                a.Hunger[idx] = r.ReadSingle(); a.Thirst[idx] = r.ReadSingle(); a.Fatigue[idx] = r.ReadSingle();
                if (!extendedAgents) continue;
                a.Comfort[idx] = r.ReadSingle();
                byte goal = r.ReadByte();
                if (goal > (byte)(social ? Goal.Retreat : lifeDetails ? Goal.Disperse : Goal.Flee)) throw new SaveFormatException("Damaged save: unknown goal.");
                a.Goal[idx] = (Goal)goal;
                a.GoalTime[idx] = r.ReadSingle();
                a.TargetId[idx] = r.ReadInt32();
                a.TargetX[idx] = r.ReadSingle(); a.TargetZ[idx] = r.ReadSingle();
                a.Age[idx] = r.ReadSingle(); a.Lifespan[idx] = r.ReadSingle();
                a.Timer[idx] = r.ReadSingle(); a.Cooldown[idx] = r.ReadSingle();
                if (!lifeDetails) continue;
                byte species = r.ReadByte();
                if (species >= SpeciesCatalog.Frogs.Length) throw new SaveFormatException("Damaged save: unknown frog species.");
                a.Species[idx] = species;
                a.MateSpecies[idx] = species; // before version 6 every pair was of one species
                byte sex = r.ReadByte();
                if (sex > (byte)Sex.Male) throw new SaveFormatException("Damaged save: unknown sex.");
                a.Sex[idx] = (Sex)sex;
                byte stage = r.ReadByte();
                if (stage > (byte)LifeStage.Elder) throw new SaveFormatException("Damaged save: unknown life stage.");
                a.Stage[idx] = (LifeStage)stage;
                a.Growth[idx] = r.ReadSingle();
                a.Stress[idx] = r.ReadSingle();
                a.MotherId[idx] = r.ReadInt32(); a.FatherId[idx] = r.ReadInt32(); a.MateId[idx] = r.ReadInt32();
                a.Gravid[idx] = r.ReadSingle(); a.BreedCooldown[idx] = r.ReadSingle();
                a.Genes[idx] = Genome.Read(r, phase3);
                a.MateGenes[idx] = Genome.Read(r, phase3);
                if (!social) continue;
                a.Social[idx] = r.ReadSingle();
                a.Retreat[idx] = r.ReadSingle();
                a.HasHome[idx] = r.ReadBoolean();
                a.HomeX[idx] = r.ReadSingle(); a.HomeZ[idx] = r.ReadSingle();
                if (!phase3) continue;
                byte mateSpecies = r.ReadByte();
                if (mateSpecies >= SpeciesCatalog.Frogs.Length) throw new SaveFormatException("Damaged save: unknown frog species.");
                a.MateSpecies[idx] = mateSpecies;
            }
            a.SetNextId(nextId);
            return world;
        }

        private static int ReadCount(BinaryReader r, int max)
        {
            int n = r.ReadInt32();
            if (n < 0 || n > max) throw new SaveFormatException("Damaged save: impossible item count.");
            return n;
        }
    }
}
