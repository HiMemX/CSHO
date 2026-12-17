using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using HoArchive;

namespace SB09WiiAsset
{
    public class SkeletonBlob : Asset.AssetEntity
    {
        private const int HeaderSize = 0x0C;
        private const int ClusterSize = 0x20;
        private const int MatrixSize = 0x30;

        private readonly byte[] clusterData = Array.Empty<byte>();
        private readonly int originalDataStart = HeaderSize;

        public byte Pad { get; set; }
        public ushort SkinJointTotal { get; set; }
        public ushort TotalTransformCount { get; set; }
        public uint MorphWeightTotal { get; set; }
        public byte EvaluatorCount { get; private set; }
        public byte GroupCount { get; private set; }
        public byte SkinClusterCount { get; private set; }

        public EvaluatorInfo[] Evaluators { get; set; } = Array.Empty<EvaluatorInfo>();
        public GroupNode[] Groups { get; set; } = Array.Empty<GroupNode>();
        public IReadOnlyList<SkinCluster> SkinClusters { get; } = Array.Empty<SkinCluster>();

        // All cluster pointers are relative to the beginning of the asset.
        // Keeping a shared buffer preserves padding, inactive pointers and aliased records.
        [Browsable(false)]
        public ReadOnlyMemory<byte> DataAfterClusters => clusterData;

        public SkeletonBlob() { }

        public SkeletonBlob(MemoryStreamEndian file)
        {
            CheckEndian(file);
            long start = file.Position;
            if (file.Length - start < HeaderSize)
                throw new InvalidDataException("Truncated SkeletonBlob header.");

            int evaluatorCount = file.ReadByte();
            int groupCount = file.ReadByte();
            int clusterCount = file.ReadByte();
            EvaluatorCount = (byte)evaluatorCount;
            GroupCount = (byte)groupCount;
            SkinClusterCount = (byte)clusterCount;
            Pad = file.ReadByte();
            SkinJointTotal = file.ReadUInt16E();
            TotalTransformCount = file.ReadUInt16E();
            MorphWeightTotal = file.ReadUInt32E();

            int dataStart = HeaderSize + 4 * (evaluatorCount + groupCount) + ClusterSize * clusterCount;
            if (file.Length - start < dataStart)
                throw new InvalidDataException("Truncated SkeletonBlob inline tables.");

            Evaluators = new EvaluatorInfo[evaluatorCount];
            for (int i = 0; i < Evaluators.Length; i++)
                Evaluators[i] = new EvaluatorInfo(file);
            Groups = new GroupNode[groupCount];
            for (int i = 0; i < Groups.Length; i++)
                Groups[i] = new GroupNode(file);

            long clusterTableStart = file.Position;
            file.Position = start + dataStart;
            clusterData = file.ReadBytes(checked((int)(file.Length - file.Position)));
            file.Position = clusterTableStart;
            var clusters = new SkinCluster[clusterCount];
            for (int i = 0; i < clusters.Length; i++)
                clusters[i] = new SkinCluster(file, clusterData, dataStart);
            SkinClusters = Array.AsReadOnly(clusters);
            file.Position = file.Length;
            originalDataStart = dataStart;
        }

        public override void Update(TOCEntry entry)
        {
            base.Update(entry);
            UpdateLayout();
        }

        private void UpdateLayout()
        {
            if (Evaluators.Length > byte.MaxValue || Groups.Length > byte.MaxValue)
                throw new InvalidDataException("SkeletonBlob inline table count exceeds 255.");
            EvaluatorCount = (byte)Evaluators.Length;
            GroupCount = (byte)Groups.Length;
            SkinClusterCount = (byte)SkinClusters.Count;
            SkinJointTotal = checked((ushort)SkinClusters
                .Where(cluster => cluster.JointCount != 0)
                .Select(cluster => cluster.JointStart + cluster.JointCount)
                .DefaultIfEmpty(0)
                .Max());
            TotalTransformCount = checked((ushort)Evaluators.Sum(evaluator => evaluator.TransformCount));
            int dataStart = HeaderSize + 4 * (EvaluatorCount + GroupCount) + ClusterSize * SkinClusterCount;
            if ((dataStart - originalDataStart) % 16 != 0 && SkinJointTotal != 0)
                throw new InvalidDataException("This inline table resize would misalign the bind matrix tables.");
            foreach (SkinCluster cluster in SkinClusters)
                cluster.Update(dataStart - originalDataStart);
        }

        public override void Save(MemoryStreamEndian file)
        {
            CheckEndian(file);
            UpdateLayout();
            file.WriteByte(EvaluatorCount);
            file.WriteByte(GroupCount);
            file.WriteByte(SkinClusterCount);
            file.WriteByte(Pad);
            file.WriteE(SkinJointTotal);
            file.WriteE(TotalTransformCount);
            file.WriteE(MorphWeightTotal);
            foreach (EvaluatorInfo evaluator in Evaluators)
                evaluator.Save(file);
            foreach (GroupNode group in Groups)
                group.Save(file);
            foreach (SkinCluster cluster in SkinClusters)
                cluster.Save(file);
            file.Write(clusterData, 0, clusterData.Length);
        }

        private static void CheckEndian(MemoryStreamEndian file)
        {
            if (file.endianness)
                throw new InvalidDataException("Wii SkeletonBlob requires a big-endian stream.");
        }

        [TypeConverter(typeof(ExpandableObjectConverter))]
        public class EvaluatorInfo
        {
            public byte TransformCount { get; set; }
            public byte TranslationChannel { get; set; }
            public byte QuaternionChannel { get; set; }
            public byte ScaleChannel { get; set; }

            public EvaluatorInfo() { }

            internal EvaluatorInfo(MemoryStreamEndian file)
            {
                TransformCount = file.ReadByte();
                TranslationChannel = file.ReadByte();
                QuaternionChannel = file.ReadByte();
                ScaleChannel = file.ReadByte();
            }

            internal void Save(MemoryStreamEndian file)
            {
                file.WriteByte(TransformCount);
                file.WriteByte(TranslationChannel);
                file.WriteByte(QuaternionChannel);
                file.WriteByte(ScaleChannel);
            }
        }

        [TypeConverter(typeof(ExpandableObjectConverter))]
        public class GroupNode
        {
            public ushort EvaluatorIndex { get; set; }
            public short Parent { get; set; } = -1;

            public GroupNode() { }

            internal GroupNode(MemoryStreamEndian file)
            {
                EvaluatorIndex = file.ReadUInt16E();
                Parent = file.ReadInt16E();
            }

            internal void Save(MemoryStreamEndian file)
            {
                file.WriteE(EvaluatorIndex);
                file.WriteE(Parent);
            }
        }

        [TypeConverter(typeof(ExpandableObjectConverter))]
        public class SkinCluster
        {
            private readonly uint parentIndicesOffset;
            private readonly uint sectionsOffset;
            private readonly uint inverseBindOffset;
            private readonly uint descaledInverseBindOffset;
            private readonly uint geometryIndicesOffset;
            private readonly uint wiiVirtualBonesOffset;
            private int offsetDelta;

            public uint ParentIndicesOffset => Relocate(parentIndicesOffset, JointCount);
            public uint SectionsOffset => Relocate(sectionsOffset, SectionCount);
            public uint InverseBindOffset => Relocate(inverseBindOffset, JointCount);
            public uint DescaledInverseBindOffset => Relocate(descaledInverseBindOffset, JointCount);
            public uint GeometryIndicesOffset => Relocate(geometryIndicesOffset, GeometryCount);
            public uint WiiVirtualBonesOffset => Relocate(wiiVirtualBonesOffset, WiiVirtualBoneCount);
            public ushort GeometryCount => (ushort)GeometryIndices.Length;
            public byte SectionCount => (byte)Sections.Count;
            public byte JointCount => (byte)ParentIndices.Length;
            public ushort JointStart { get; set; }
            public ushort WiiVirtualBoneCount => (ushort)WiiVirtualBones.Count;

            // Write indices in place through .Span. Parent byte 0xFF marks a root.
            public Memory<byte> ParentIndices { get; }
            public Memory<byte> GeometryIndices { get; }
            public IReadOnlyList<EvaluatorSkinSection> Sections { get; }
            public IReadOnlyList<BindMatrix> InverseBindMatrices { get; }
            public IReadOnlyList<BindMatrix> DescaledInverseBindMatrices { get; }
            public IReadOnlyList<WiiVirtualBone> WiiVirtualBones { get; }

            internal SkinCluster(MemoryStreamEndian file, byte[] data, int dataStart)
            {
                parentIndicesOffset = file.ReadUInt32E();
                sectionsOffset = file.ReadUInt32E();
                inverseBindOffset = file.ReadUInt32E();
                descaledInverseBindOffset = file.ReadUInt32E();
                geometryIndicesOffset = file.ReadUInt32E();
                wiiVirtualBonesOffset = file.ReadUInt32E();
                int geometryCount = file.ReadUInt16E();
                int sectionCount = file.ReadByte();
                int jointCount = file.ReadByte();
                JointStart = file.ReadUInt16E();
                int virtualBoneCount = file.ReadUInt16E();

                ParentIndices = Slice(data, dataStart, parentIndicesOffset, jointCount);
                GeometryIndices = Slice(data, dataStart, geometryIndicesOffset, geometryCount);
                Sections = Records(Slice(data, dataStart, sectionsOffset, sectionCount * 4),
                    4, item => new EvaluatorSkinSection(item));
                InverseBindMatrices = Records(Slice(data, dataStart, inverseBindOffset, jointCount * MatrixSize),
                    MatrixSize, item => new BindMatrix(item));
                DescaledInverseBindMatrices = Records(
                    Slice(data, dataStart, descaledInverseBindOffset, jointCount * MatrixSize),
                    MatrixSize, item => new BindMatrix(item));
                WiiVirtualBones = Records(Slice(data, dataStart, wiiVirtualBonesOffset, virtualBoneCount * 4),
                    4, item => new WiiVirtualBone(item));
            }

            internal void Update(int delta) => offsetDelta = delta;

            private uint Relocate(uint offset, int count) =>
                count == 0 ? offset : checked((uint)(offset + (long)offsetDelta));

            internal void Save(MemoryStreamEndian file)
            {
                file.WriteE(ParentIndicesOffset);
                file.WriteE(SectionsOffset);
                file.WriteE(InverseBindOffset);
                file.WriteE(DescaledInverseBindOffset);
                file.WriteE(GeometryIndicesOffset);
                file.WriteE(WiiVirtualBonesOffset);
                file.WriteE(GeometryCount);
                file.WriteByte(SectionCount);
                file.WriteByte(JointCount);
                file.WriteE(JointStart);
                file.WriteE(WiiVirtualBoneCount);
            }

            private static Memory<byte> Slice(byte[] data, int dataStart, uint offset, int length)
            {
                if (length == 0)
                    return Memory<byte>.Empty;
                long index = (long)offset - dataStart;
                if (index < 0 || index + length > data.Length)
                    throw new InvalidDataException($"SkeletonBlob data at 0x{offset:X} is outside the payload.");
                return data.AsMemory((int)index, length);
            }

            private static IReadOnlyList<T> Records<T>(Memory<byte> bytes, int stride, Func<Memory<byte>, T> create)
            {
                var records = new T[bytes.Length / stride];
                for (int i = 0; i < records.Length; i++)
                    records[i] = create(bytes.Slice(i * stride, stride));
                return Array.AsReadOnly(records);
            }
        }

        [TypeConverter(typeof(ExpandableObjectConverter))]
        public class EvaluatorSkinSection
        {
            private readonly Memory<byte> bytes;

            internal EvaluatorSkinSection(Memory<byte> bytes) => this.bytes = bytes;

            public ushort Start
            {
                get => BinaryPrimitives.ReadUInt16BigEndian(bytes.Span);
                set => BinaryPrimitives.WriteUInt16BigEndian(bytes.Span, value);
            }

            public byte Size { get => bytes.Span[2]; set => bytes.Span[2] = value; }
            public byte Pad { get => bytes.Span[3]; set => bytes.Span[3] = value; }
        }

        [TypeConverter(typeof(ExpandableObjectConverter))]
        public class WiiVirtualBone
        {
            private readonly Memory<byte> bytes;

            internal WiiVirtualBone(Memory<byte> bytes) => this.bytes = bytes;

            public byte SourceJoint0 { get => bytes.Span[0]; set => bytes.Span[0] = value; }
            public byte SourceJoint1 { get => bytes.Span[1]; set => bytes.Span[1] = value; }
            public byte RawWeight0 { get => bytes.Span[2]; set => bytes.Span[2] = value; }
            public byte RawWeight1 { get => bytes.Span[3]; set => bytes.Span[3] = value; }
            public float Weight0 => RawWeight0 / 256f;
            public float Weight1 => RawWeight1 / 256f;
        }

        public class BindMatrix
        {
            private readonly Memory<byte> bytes;

            internal BindMatrix(Memory<byte> bytes) => this.bytes = bytes;

            // Flat serialized order. Keep the bitwise accessors for non-finite words and padding.
            public float this[int index]
            {
                get => BitConverter.Int32BitsToSingle(unchecked((int)ReadWord(index)));
                set => WriteWord(index, unchecked((uint)BitConverter.SingleToInt32Bits(value)));
            }

            public uint ReadWord(int index) => BinaryPrimitives.ReadUInt32BigEndian(WordBytes(index));
            public void WriteWord(int index, uint value) => BinaryPrimitives.WriteUInt32BigEndian(WordBytes(index), value);

            private Span<byte> WordBytes(int index)
            {
                if ((uint)index >= MatrixSize / 4)
                    throw new ArgumentOutOfRangeException(nameof(index));
                return bytes.Span.Slice(index * 4, 4);
            }
        }
    }
}
