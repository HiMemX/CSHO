using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Text;
using HoArchive;

namespace SB09WiiAsset
{
    public class CharacterAssets : Asset.AssetEntity
    {
        private const int HeaderSize = 0xE0;
        private const int ModelSize = 0x40;
        private const int NpcFxSize = 0x50;
        private readonly byte[] originalAsset;
        private readonly Dictionary<ModelInstanceAsset, uint> originalModelOffsets = new();
        private readonly ulong padD8;
        private readonly uint uidReferencesOffset;
        private readonly uint extraModelsOffset;
        private readonly uint npcFxOffset;
        private readonly uint originalUidReferenceCount;
        private readonly uint originalExtraModelCount;
        private readonly uint originalNpcFxCount;

        [TypeConverter(typeof(ExpandableObjectConverter))]
        public ModelInstanceAsset ModelInstance { get; set; }
        [TypeConverter(typeof(AssetIDConverter))]
        public ulong AnimationSet { get; set; }
        [TypeConverter(typeof(ExpandableObjectConverter))]
        public SoundSourcesPhysics SoundsPhysics { get; set; }
        public List<ModelInstanceAsset> ExtraModels { get; set; } = new();
        public AssetIDList UIDReferences { get; set; } = new();
        public List<NpcFxRecord> NPCFXs { get; set; } = new();

        public uint ExtraModelCount => (uint)ExtraModels.Count;
        public uint UIDReferenceCount => (uint)UIDReferences.Count;
        public uint NPCFXCount => (uint)NPCFXs.Count;

        [Browsable(false)]
        public List<instanceParam> InstanceParams => ModelInstance._instanceParams;
        [Browsable(false)]
        public List<renderCustomizer> RenderCustomizers => ModelInstance._renderCustomizers;
        [Browsable(false)]
        public ushort shadowType { get => ModelInstance.shadowType; set => ModelInstance.shadowType = value; }
        [Browsable(false)]
        public ushort shadowFlags { get => ModelInstance.shadowFlags; set => ModelInstance.shadowFlags = value; }
        [Browsable(false)]
        public RGBA8888 shadowColorOverride
        {
            get => ModelInstance.shadowColorOverride;
            set => ModelInstance.shadowColorOverride = value;
        }
        [Browsable(false)]
        public float shadowMaxDepthOverride
        {
            get => ModelInstance.shadowMaxDepthOverride;
            set => ModelInstance.shadowMaxDepthOverride = value;
        }
        [Browsable(false)]
        public float shadowStartDepthOverride
        {
            get => ModelInstance.shadowStartDepthOverride;
            set => ModelInstance.shadowStartDepthOverride = value;
        }
        [Browsable(false)]
        public uint shadowMinBlurOverride
        {
            get => ModelInstance.shadowMinBlurOverride;
            set => ModelInstance.shadowMinBlurOverride = value;
        }
        [Browsable(false)]
        public uint shadowMaxBlurOverride
        {
            get => ModelInstance.shadowMaxBlurOverride;
            set => ModelInstance.shadowMaxBlurOverride = value;
        }

        [TypeConverter(typeof(AssetIDConverter))]
        public ulong ModelPrototypeID
        {
            get => ModelInstance.modelPrototypeID;
            set => ModelInstance.modelPrototypeID = value;
        }

        [TypeConverter(typeof(AssetIDConverter))]
        public ulong LightKitID
        {
            get => ModelInstance.lightKitID;
            set => ModelInstance.lightKitID = value;
        }

        [TypeConverter(typeof(AssetIDConverter))]
        public ulong ParentID
        {
            get => ModelInstance.parentID;
            set => ModelInstance.parentID = value;
        }

        [TypeConverter(typeof(AssetIDConverter))]
        public ulong LightEffect { get; set; }
        [TypeConverter(typeof(AssetIDConverter))]
        public ulong DefaultPerception { get; set; }

        // These tables are empty in the reference corpus. Retain their descriptors and data verbatim.
        public TableLocation IncludedCharacterAssets { get; }
        public TableLocation ExtraAnimations { get; }
        public TableLocation UIDModelReferences { get; }
        public TableLocation Shrapnel { get; }
        public TableLocation Parameters { get; }
        public TableLocation Weapons { get; }

        public CharacterAssets() : this(CreateEmptyAsset()) { }

        private CharacterAssets(byte[] asset) : this(new MemoryStreamEndian(asset, false)) { }

        public CharacterAssets(MemoryStreamEndian file)
        {
            long length = file.Length - file.Position;
            if (file.endianness || length < HeaderSize)
                throw new InvalidDataException("Expected a complete big-endian Wii CharacterAssets header.");

            originalAsset = file.ReadBytes(checked((int)length));
            using MemoryStreamEndian asset = new(originalAsset, false);
            ModelInstance = ReadModel(asset, 0);
            asset.Position = 0x40;
            AnimationSet = asset.ReadUInt64E();
            CheckSoundSource(asset, 0x48);
            CheckSoundSource(asset, 0x54);
            CheckSoundSource(asset, 0x60);
            asset.Position = 0x48;
            SoundsPhysics = new SoundSourcesPhysics(asset);

            IncludedCharacterAssets = new TableLocation(asset);
            originalExtraModelCount = asset.ReadUInt32E();
            extraModelsOffset = asset.ReadUInt32E();
            ExtraAnimations = new TableLocation(asset);
            originalUidReferenceCount = asset.ReadUInt32E();
            uidReferencesOffset = asset.ReadUInt32E();
            UIDModelReferences = new TableLocation(asset);
            Shrapnel = new TableLocation(asset);
            LightEffect = asset.ReadUInt64E();
            originalNpcFxCount = asset.ReadUInt32E();
            npcFxOffset = asset.ReadUInt32E();
            DefaultPerception = asset.ReadUInt64E();
            Parameters = new TableLocation(asset);
            Weapons = new TableLocation(asset);
            padD8 = asset.ReadUInt64E();

            CheckSpan(extraModelsOffset, originalExtraModelCount, ModelSize);
            for (uint i = 0; i < originalExtraModelCount; i++)
                ExtraModels.Add(ReadModel(asset, extraModelsOffset + i * ModelSize));
            CheckSpan(uidReferencesOffset, originalUidReferenceCount, 8);
            if (originalUidReferenceCount != 0)
            {
                asset.Position = uidReferencesOffset;
                UIDReferences = new AssetIDList(asset, originalUidReferenceCount);
            }
            CheckSpan(npcFxOffset, originalNpcFxCount, NpcFxSize);
            if (originalNpcFxCount != 0)
            {
                asset.Position = npcFxOffset;
                for (uint i = 0; i < originalNpcFxCount; i++)
                    NPCFXs.Add(new NpcFxRecord(asset));
            }
        }

        public ulong GetModelID() => ModelPrototypeID;

        public override void Update(TOCEntry entry)
        {
            base.Update(entry);
            UpdateRecords();
        }

        private void UpdateRecords()
        {
            UpdateModel(ModelInstance);
            foreach (ModelInstanceAsset model in ExtraModels)
                UpdateModel(model);
            SoundsPhysics.Update();
        }

        private static void UpdateModel(ModelInstanceAsset model)
        {
            // The common ModelInstanceAsset.Update also assigns the asset's own UID.
            // CharacterAssets models carry their individual serialized parent IDs.
            model.instanceParamCount = (uint)model._instanceParams.Count;
            model.renderCustomizerCount = (uint)model._renderCustomizers.Count;
            foreach (instanceParam parameter in model._instanceParams)
                parameter.Update();
            foreach (renderCustomizer customizer in model._renderCustomizers)
                customizer.Update();
        }

        public override void Save(MemoryStreamEndian file)
        {
            if (file.endianness)
                throw new InvalidDataException("Wii CharacterAssets requires a big-endian stream.");
            UpdateRecords();

            // Build offsets relative to this asset even when the caller's stream has a prefix.
            using MemoryStreamEndian output = new(false);
            output.Write(originalAsset);
            using MemoryStreamEndian models = new(false);
            foreach (ModelInstanceAsset model in ExtraModels)
                WriteModel(models, output, model);
            uint modelsOffset = Place(output, extraModelsOffset, originalExtraModelCount, ModelSize, models.ToArray(), 16);
            uint refsOffset = Place(output, uidReferencesOffset, originalUidReferenceCount, 8,
                Encode(UIDReferences.Save), 8);
            uint effectsOffset = Place(output, npcFxOffset, originalNpcFxCount, NpcFxSize,
                Encode(stream =>
                {
                    foreach (NpcFxRecord record in NPCFXs)
                        record.Save(stream);
                }), 16);

            using MemoryStreamEndian header = new(false);
            WriteModel(header, output, ModelInstance);
            header.WriteE(AnimationSet);
            WriteSoundSource(header, output, SoundsPhysics.SoundHit, 0x48);
            WriteSoundSource(header, output, SoundsPhysics.SoundScrape, 0x54);
            WriteSoundSource(header, output, SoundsPhysics.SoundRoll, 0x60);
            SoundsPhysics.PhysicsData.Save(header);
            IncludedCharacterAssets.Save(header);
            new TableLocation(ExtraModelCount, modelsOffset).Save(header);
            ExtraAnimations.Save(header);
            new TableLocation(UIDReferenceCount, refsOffset).Save(header);
            UIDModelReferences.Save(header);
            Shrapnel.Save(header);
            header.WriteE(LightEffect);
            new TableLocation(NPCFXCount, effectsOffset).Save(header);
            header.WriteE(DefaultPerception);
            Parameters.Save(header);
            Weapons.Save(header);
            header.WriteE(padD8);

            output.Position = 0;
            output.Write(header.ToArray());
            file.Write(output.ToArray());
        }

        private ModelInstanceAsset ReadModel(MemoryStreamEndian asset, uint offset)
        {
            asset.Position = offset + 0x10;
            uint parameterCount = asset.ReadUInt32E();
            uint customizerCount = asset.ReadUInt32E();
            CheckSpan(asset.ReadUInt32E(), parameterCount, 0x18);
            CheckSpan(asset.ReadUInt32E(), customizerCount, 0x10);
            asset.Position = offset;
            var model = new ModelInstanceAsset(asset);
            originalModelOffsets.Add(model, offset);
            return model;
        }

        private void WriteModel(MemoryStreamEndian header, MemoryStreamEndian output, ModelInstanceAsset model)
        {
            uint parameters = 0;
            uint customizers = 0;
            uint parameterCount = 0;
            uint customizerCount = 0;
            if (originalModelOffsets.TryGetValue(model, out uint modelOffset))
            {
                parameterCount = ReadWord(modelOffset + 0x10);
                customizerCount = ReadWord(modelOffset + 0x14);
                parameters = ReadWord(modelOffset + 0x18);
                customizers = ReadWord(modelOffset + 0x1C);
            }
            uint parameterOffset = Place(output, parameters, parameterCount, 0x18, Encode(stream =>
            {
                foreach (instanceParam parameter in model._instanceParams)
                    parameter.Save(stream);
            }), 8);
            uint customizerOffset = Place(output, customizers, customizerCount, 0x10, Encode(stream =>
            {
                foreach (renderCustomizer customizer in model._renderCustomizers)
                    customizer.Save(stream);
            }), 8);

            long start = header.Position;
            uint previousParameters = model.instanceParams._p;
            uint previousCustomizers = model.renderCustomizers._p;
            try
            {
                model.Save(header);
                header.Position = start + 0x18;
                header.WriteE(parameterOffset);
                header.WriteE(customizerOffset);
                header.Position = start + ModelSize;
            }
            finally
            {
                model.instanceParams._p = previousParameters;
                model.renderCustomizers._p = previousCustomizers;
            }
        }

        private void CheckSoundSource(MemoryStreamEndian asset, uint header)
        {
            uint source = ReadWord(header + 4);
            CheckSpan(source, 1, 1);
            if (Array.IndexOf(originalAsset, (byte)0, (int)source) < 0)
                throw new InvalidDataException("Unterminated CharacterAssets sound source.");
            uint indices = ReadWord(header + 8);
            CheckSpan(indices, 1, 4);
            asset.Position = indices;
            CheckSpan(indices + 4, asset.ReadUInt32E(), 4);
        }

        private void WriteSoundSource(MemoryStreamEndian header, MemoryStreamEndian output, SoundBankSource source, uint start)
        {
            uint nameOffset = ReadWord(start + 4);
            int nameSize = Array.IndexOf(originalAsset, (byte)0, (int)nameOffset) - (int)nameOffset + 1;
            if (source.sourceString.str.IndexOf('\0') >= 0)
                throw new InvalidDataException("CharacterAssets sound source contains an embedded terminator.");
            // CSHO's padded string reader maps each byte to a character.
            if (source.sourceString.str.Any(character => character > byte.MaxValue))
                throw new InvalidDataException("CharacterAssets sound source contains an unencodable character.");
            byte[] name = Encoding.Latin1.GetBytes(source.sourceString.str + "\0");
            uint indicesOffset = ReadWord(start + 8);
            uint indicesSize = checked(4 + ReadWord(indicesOffset) * 4);
            header.WriteByte(source.streamed);
            header.WriteByte(source.pad1);
            header.WriteByte(source.pad2);
            header.WriteByte(source.pad3);
            header.WriteE(Place(output, nameOffset, (uint)nameSize, 1, name, 4));
            header.WriteE(Place(output, indicesOffset, indicesSize, 1, Encode(source.indices.indices.Save), 4));
        }

        private uint Place(MemoryStreamEndian output, uint offset, uint count, int stride, byte[] records, int alignment)
        {
            if (records.Length == 0)
                return offset;
            long oldSize = (long)count * stride;
            if (oldSize == records.Length &&
                originalAsset.AsSpan((int)offset, records.Length).SequenceEqual(records))
                return offset;

            // Keep the original data for any undiscovered pointers. Redirect only the edited table.
            output.Position = output.Length;
            output.PadAlign((uint)alignment, 0);
            uint newOffset = checked((uint)output.Position);
            output.Write(records);
            return newOffset;
        }

        private void CheckSpan(uint offset, uint count, int stride)
        {
            if (count != 0 && (offset < HeaderSize || offset + (long)count * stride > originalAsset.Length))
                throw new InvalidDataException("CharacterAssets table outside the asset.");
        }

        private uint ReadWord(uint offset) =>
            System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(originalAsset.AsSpan((int)offset, 4));

        private static byte[] Encode(Action<MemoryStreamEndian> write)
        {
            using MemoryStreamEndian stream = new(false);
            write(stream);
            return stream.ToArray();
        }

        private static byte[] CreateEmptyAsset()
        {
            using MemoryStreamEndian file = new(false);
            file.Pad(0x100, 0);
            for (uint i = 0; i < 3; i++)
            {
                uint offset = HeaderSize + i * 8;
                file.Position = 0x4C + i * 12;
                file.WriteE(offset);
                file.WriteE(offset + 4);
            }
            file.Position = 0x18;
            file.WriteE((uint)HeaderSize);
            file.WriteE((uint)HeaderSize);
            foreach (int descriptor in new[] { 0x80, 0x88, 0x90, 0x98, 0xA0, 0xA8, 0xB8, 0xC8, 0xD0 })
            {
                file.Position = descriptor + 4;
                file.WriteE(descriptor == 0x80 ? 0xF8u : 0x100u);
            }
            return file.ToArray();
        }

        [TypeConverter(typeof(ExpandableObjectConverter))]
        public class TableLocation
        {
            public uint Count { get; }
            public uint Offset { get; }

            internal TableLocation(MemoryStreamEndian file) : this(file.ReadUInt32E(), file.ReadUInt32E()) { }

            internal TableLocation(uint count, uint offset)
            {
                Count = count;
                Offset = offset;
            }

            internal void Save(MemoryStreamEndian file)
            {
                file.WriteE(Count);
                file.WriteE(Offset);
            }
        }

        [TypeConverter(typeof(ExpandableObjectConverter))]
        public class NpcFxRecord
        {
            public uint NameHash { get; set; }
            public uint EffectType { get; private set; }
            public uint OwnerWord { get; set; }
            public uint Padding { get; set; }

            // Types 0 and 1 are script variants. Setup looks up the scene object at record +0x30.
            [TypeConverter(typeof(AssetIDConverter))]
            public ulong ScriptTargetID
            {
                get
                {
                    CheckScriptType();
                    return ((ulong)PayloadWords[8] << 32) | PayloadWords[9];
                }
                set
                {
                    CheckScriptType();
                    PayloadWords[8] = (uint)(value >> 32);
                    PayloadWords[9] = (uint)value;
                }
            }

            // Variant payload at +0x10. The executable fixes four nested records for type 2.
            // Preserve their offset words and the unresolved words in the script variants.
            [Browsable(false)]
            public uint[] PayloadWords { get; } = new uint[16];

            public NpcFxRecord() { }
            public NpcFxRecord(uint scriptType)
            {
                if (scriptType > 1)
                    throw new ArgumentOutOfRangeException(nameof(scriptType));
                EffectType = scriptType;
            }

            internal NpcFxRecord(MemoryStreamEndian file)
            {
                NameHash = file.ReadUInt32E();
                EffectType = file.ReadUInt32E();
                OwnerWord = file.ReadUInt32E();
                Padding = file.ReadUInt32E();
                for (int i = 0; i < PayloadWords.Length; i++)
                    PayloadWords[i] = file.ReadUInt32E();
            }

            internal void Save(MemoryStreamEndian file)
            {
                file.WriteE(NameHash);
                file.WriteE(EffectType);
                file.WriteE(OwnerWord);
                file.WriteE(Padding);
                foreach (uint word in PayloadWords)
                    file.WriteE(word);
            }

            private void CheckScriptType()
            {
                if (EffectType > 1)
                    throw new InvalidOperationException("This NPC FX variant does not use a script target ID.");
            }
        }
    }
}
