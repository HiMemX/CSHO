using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using HoArchive;

namespace SB09WiiAsset
{
    public class NPCTemplate : Asset.AssetEntity
    {
        private const int HeaderSize = 0x128;
        private const int CollectibleSize = 0x10;
        private readonly byte[] beforeCollectibles = Array.Empty<byte>();
        private readonly byte[] afterCollectibles = Array.Empty<byte>();
        private readonly bool hasNullCollectiblesOffset;
        private uint pad114;

        [TypeConverter(typeof(AssetIDConverter))]
        public ulong ChrAssetID { get; set; }
        public float ModelScaleMult { get; set; } = 1f;
        public byte CollisionType { get; set; }
        public byte CollisionShape { get; set; }
        public byte CollisionRotWithNPC { get; set; }
        public byte CollisionMainAxis { get; set; }
        public byte CollideWithPlayer { get; set; }
        private byte pad11;
        private ushort pad12;
        [TypeConverter(typeof(ExpandableObjectConverter))]
        public float3 BoundOffset { get; set; } = new();
        [TypeConverter(typeof(ExpandableObjectConverter))]
        public float3 BoundScaleV { get; set; } = new();
        public uint UserData { get; set; }
        [TypeConverter(typeof(AssetIDConverter))]
        public ulong BehaviorSet { get; set; }
        public uint flags { get; set; }
        public byte PlanktonTargetable { get; set; }
        private byte pad3D;
        private ushort pad3E;
        public int PlanktonTargetBone { get; set; }
        public byte EnableHeadTracking { get; set; }
        private byte pad45;
        private ushort pad46;
        public int FirstHeadBone { get; set; }
        public int LastHeadBone { get; set; }
        public int FacingDirBone { get; set; }
        public float MinPitch { get; set; }
        public float MaxPitch { get; set; }
        public float MinYaw { get; set; }
        public float MaxYaw { get; set; }
        public float StopTrackDistance { get; set; }
        public byte EnableJawFlapping { get; set; }
        private byte pad69;
        public short FirstBone { get; set; }
        public short LastBone { get; set; }
        private ushort pad6E;
        [TypeConverter(typeof(AssetIDConverter))]
        public ulong CombatAsset { get; set; }
        [TypeConverter(typeof(AssetIDConverter))]
        public ulong NPCCounterPattern { get; set; }
        public byte IsBoss { get; set; }
        private byte pad81;
        private ushort pad82;
        public float VisibleRangeDEPRECATED { get; set; }
        public float AttackRangeDEPRECATED { get; set; }
        public float HoverHeight { get; set; }
        public byte MovementStyle { get; set; }
        private byte pad91;
        private ushort pad92;
        public float LeanSpringTension { get; set; }
        public float LeanRange { get; set; }
        [TypeConverter(typeof(ExpandableObjectConverter))]
        public MovementType MoseyData { get; set; } = new();
        [TypeConverter(typeof(ExpandableObjectConverter))]
        public MovementType WalkData { get; set; } = new();
        [TypeConverter(typeof(ExpandableObjectConverter))]
        public MovementType JogData { get; set; } = new();
        [TypeConverter(typeof(ExpandableObjectConverter))]
        public MovementType RunData { get; set; } = new();
        [TypeConverter(typeof(ExpandableObjectConverter))]
        public MovementType SprintData { get; set; } = new();
        [TypeConverter(typeof(ExpandableObjectConverter))]
        public MovementType StalkData { get; set; } = new();
        [TypeConverter(typeof(ExpandableObjectConverter))]
        public MovementType ChargeData { get; set; } = new();
        public List<Collectible> Collectibles { get; set; } = new();
        public uint CollectibleCount { get; private set; }
        public uint CollectibleOffset { get; private set; } = HeaderSize;
        [TypeConverter(typeof(AssetIDConverter))]
        public ulong CarlAnims { get; set; }
        [TypeConverter(typeof(AssetIDConverter))]
        public ulong RussellAnims { get; set; }

        public NPCTemplate() { }

        public NPCTemplate(MemoryStreamEndian file)
        {
            long start = file.Position;
            long length = file.Length - start;
            if (length < HeaderSize)
                throw new InvalidDataException("Truncated NPCTemplate header.");

            ChrAssetID = file.ReadUInt64E();
            ModelScaleMult = file.ReadFloat32E();
            CollisionType = file.ReadByte();
            CollisionShape = file.ReadByte();
            CollisionRotWithNPC = file.ReadByte();
            CollisionMainAxis = file.ReadByte();
            CollideWithPlayer = file.ReadByte();
            pad11 = file.ReadByte();
            pad12 = file.ReadUInt16E();
            BoundOffset = new float3(file);
            BoundScaleV = new float3(file);
            UserData = file.ReadUInt32E();
            BehaviorSet = file.ReadUInt64E();
            flags = file.ReadUInt32E();
            PlanktonTargetable = file.ReadByte();
            pad3D = file.ReadByte();
            pad3E = file.ReadUInt16E();
            PlanktonTargetBone = file.ReadInt32E();
            EnableHeadTracking = file.ReadByte();
            pad45 = file.ReadByte();
            pad46 = file.ReadUInt16E();
            FirstHeadBone = file.ReadInt32E();
            LastHeadBone = file.ReadInt32E();
            FacingDirBone = file.ReadInt32E();
            MinPitch = file.ReadFloat32E();
            MaxPitch = file.ReadFloat32E();
            MinYaw = file.ReadFloat32E();
            MaxYaw = file.ReadFloat32E();
            StopTrackDistance = file.ReadFloat32E();
            EnableJawFlapping = file.ReadByte();
            pad69 = file.ReadByte();
            FirstBone = file.ReadInt16E();
            LastBone = file.ReadInt16E();
            pad6E = file.ReadUInt16E();
            CombatAsset = file.ReadUInt64E();
            NPCCounterPattern = file.ReadUInt64E();
            IsBoss = file.ReadByte();
            pad81 = file.ReadByte();
            pad82 = file.ReadUInt16E();
            VisibleRangeDEPRECATED = file.ReadFloat32E();
            AttackRangeDEPRECATED = file.ReadFloat32E();
            HoverHeight = file.ReadFloat32E();
            MovementStyle = file.ReadByte();
            pad91 = file.ReadByte();
            pad92 = file.ReadUInt16E();
            LeanSpringTension = file.ReadFloat32E();
            LeanRange = file.ReadFloat32E();
            MoseyData = new MovementType(file);
            WalkData = new MovementType(file);
            JogData = new MovementType(file);
            RunData = new MovementType(file);
            SprintData = new MovementType(file);
            StalkData = new MovementType(file);
            ChargeData = new MovementType(file);
            uint count = file.ReadUInt32E();
            uint offset = file.ReadUInt32E();
            pad114 = file.ReadUInt32E();
            CarlAnims = file.ReadUInt64E();
            RussellAnims = file.ReadUInt64E();

            hasNullCollectiblesOffset = offset == 0;
            CollectibleCount = count;
            CollectibleOffset = offset;
            if (hasNullCollectiblesOffset && count == 0)
            {
                afterCollectibles = file.ReadBytes(checked((int)(length - HeaderSize)));
                return;
            }

            long tableEnd = (long)offset + (long)count * CollectibleSize;
            if (offset < HeaderSize || tableEnd > length)
                throw new InvalidDataException("NPCTemplate collectible table outside the asset.");
            beforeCollectibles = file.ReadBytes(checked((int)(offset - HeaderSize)));
            for (uint i = 0; i < count; i++)
                Collectibles.Add(new Collectible(file));
            afterCollectibles = file.ReadBytes(checked((int)(length - tableEnd)));
        }

        public override void Update(TOCEntry entry)
        {
            base.Update(entry);
            UpdateCollectibles();
        }

        private void UpdateCollectibles()
        {
            CollectibleCount = (uint)Collectibles.Count;
            CollectibleOffset = hasNullCollectiblesOffset && CollectibleCount == 0
                ? 0u : (uint)(HeaderSize + beforeCollectibles.Length);
        }

        public override void Save(MemoryStreamEndian file)
        {
            UpdateCollectibles();
            file.WriteE(ChrAssetID);
            file.WriteE(ModelScaleMult);
            file.WriteByte(CollisionType);
            file.WriteByte(CollisionShape);
            file.WriteByte(CollisionRotWithNPC);
            file.WriteByte(CollisionMainAxis);
            file.WriteByte(CollideWithPlayer);
            file.WriteByte(pad11);
            file.WriteE(pad12);
            BoundOffset.Save(file);
            BoundScaleV.Save(file);
            file.WriteE(UserData);
            file.WriteE(BehaviorSet);
            file.WriteE(flags);
            file.WriteByte(PlanktonTargetable);
            file.WriteByte(pad3D);
            file.WriteE(pad3E);
            file.WriteE(PlanktonTargetBone);
            file.WriteByte(EnableHeadTracking);
            file.WriteByte(pad45);
            file.WriteE(pad46);
            file.WriteE(FirstHeadBone);
            file.WriteE(LastHeadBone);
            file.WriteE(FacingDirBone);
            file.WriteE(MinPitch);
            file.WriteE(MaxPitch);
            file.WriteE(MinYaw);
            file.WriteE(MaxYaw);
            file.WriteE(StopTrackDistance);
            file.WriteByte(EnableJawFlapping);
            file.WriteByte(pad69);
            file.WriteE(FirstBone);
            file.WriteE(LastBone);
            file.WriteE(pad6E);
            file.WriteE(CombatAsset);
            file.WriteE(NPCCounterPattern);
            file.WriteByte(IsBoss);
            file.WriteByte(pad81);
            file.WriteE(pad82);
            file.WriteE(VisibleRangeDEPRECATED);
            file.WriteE(AttackRangeDEPRECATED);
            file.WriteE(HoverHeight);
            file.WriteByte(MovementStyle);
            file.WriteByte(pad91);
            file.WriteE(pad92);
            file.WriteE(LeanSpringTension);
            file.WriteE(LeanRange);
            MoseyData.Save(file);
            WalkData.Save(file);
            JogData.Save(file);
            RunData.Save(file);
            SprintData.Save(file);
            StalkData.Save(file);
            ChargeData.Save(file);
            file.WriteE(CollectibleCount);
            file.WriteE(CollectibleOffset);
            file.WriteE(pad114);
            file.WriteE(CarlAnims);
            file.WriteE(RussellAnims);

            file.Write(beforeCollectibles, 0, beforeCollectibles.Length);
            foreach (Collectible collectible in Collectibles)
                collectible.Save(file);
            file.Write(afterCollectibles, 0, afterCollectibles.Length);
        }

        public class MovementType
        {
            public float MaxSpeed { get; set; }
            public float MaxAcceleration { get; set; }
            public float TurningRadius { get; set; }
            public float TurnSpring { get; set; }

            public MovementType() { }

            public MovementType(MemoryStreamEndian file)
            {
                MaxSpeed = file.ReadFloat32E();
                MaxAcceleration = file.ReadFloat32E();
                TurningRadius = file.ReadFloat32E();
                TurnSpring = file.ReadFloat32E();
            }

            public void Save(MemoryStreamEndian file)
            {
                file.WriteE(MaxSpeed);
                file.WriteE(MaxAcceleration);
                file.WriteE(TurningRadius);
                file.WriteE(TurnSpring);
            }
        }

        public class Collectible
        {
            public uint Type { get; set; }
            private uint pad04;
            [TypeConverter(typeof(AssetIDConverter))]
            public ulong SpawnerID { get; set; }

            public Collectible() { }

            public Collectible(MemoryStreamEndian file)
            {
                Type = file.ReadUInt32E();
                pad04 = file.ReadUInt32E();
                SpawnerID = file.ReadUInt64E();
            }

            public void Save(MemoryStreamEndian file)
            {
                file.WriteE(Type);
                file.WriteE(pad04);
                file.WriteE(SpawnerID);
            }
        }
    }
}
