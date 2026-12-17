
using System.Collections.Generic;
using System.ComponentModel;

namespace SB09WiiAsset{
    public class Effect : Asset.AssetEntity{
        [TypeConverter(typeof(ExpandableObjectConverter))]
        public MaterialParamFormatTableAsset_Array3 paramFormats {get; set; } = new(); // Not a usual array because of fixed size, this makes editing them easier
        public byte techCount = 0; // As in Technique
        public byte lodCount = 0;
        public ushort featureCount = 0;
        public ushort passCount = 0;
        public ushort shaderCount = 0;
        public ushort effectFlags {get; set;} = 0;
        // 6 bytes padding

        // Lists not in DWARF
        public List<Shader> shaders {get; set;} = new();
        public List<Technique> techniques {get; set;} = new();
        public List<Feature> features {get; set;} = new();
        public List<LOD> lods {get; set;} = new();
        public List<Pass> passes {get; set;} = new();

        public Effect(){}

        public Effect(HoArchive.MemoryStreamEndian file){
            paramFormats = new MaterialParamFormatTableAsset_Array3(new List<MaterialParamFormatTableAsset> {new(file), new(file), new(file)});
            techCount = file.ReadByte();
            lodCount = file.ReadByte();
            featureCount = file.ReadUInt16E();
            passCount = file.ReadUInt16E();
            shaderCount = file.ReadUInt16E();
            effectFlags = file.ReadUInt16E();

            file.Position += 0x06; // Padding bytes

            shaders = new();
            techniques = new();
            features = new();
            lods = new();
            passes = new();

            for(int i=0; i<shaderCount; i++){ shaders.Add(new Shader(file));}
            for(int i=0; i<techCount; i++){ techniques.Add(new Technique(file));}
            for(int i=0; i<featureCount; i++){ features.Add(new Feature(file));}
            for(int i=0; i<lodCount; i++){ lods.Add(new LOD(file));}
            for(int i=0; i<passCount; i++){ passes.Add(new Pass(file));}
        }

        public override void Update(HoArchive.TOCEntry entry){
            base.Update(entry);

            paramFormats.element0.Update();
            paramFormats.element1.Update();
            paramFormats.element2.Update();
            
            shaderCount = (ushort)shaders.Count;
            techCount = (byte)techniques.Count;
            featureCount = (ushort)features.Count;
            lodCount = (byte)lods.Count;
            passCount = (ushort)passes.Count;

            for(int i=0; i<shaderCount; i++){
                shaders[i].Update();
            }
        }

        public override void Save(HoArchive.MemoryStreamEndian file){
            paramFormats.element0.Save(file);
            paramFormats.element1.Save(file);
            paramFormats.element2.Save(file);

            file.WriteE(techCount);
            file.WriteE(lodCount);
            file.WriteE(featureCount);
            file.WriteE(passCount);
            file.WriteE(shaderCount);
            file.WriteE(effectFlags);
            file.Pad(6, 0);

            for(int i=0; i<shaderCount; i++){ shaders[i].Save(file); }
            for(int i=0; i<techCount; i++){ techniques[i].Save(file); }
            for(int i=0; i<featureCount; i++){ features[i].Save(file); }
            for(int i=0; i<lodCount; i++){ lods[i].Save(file); }
            for(int i=0; i<passCount; i++){ passes[i].Save(file); }

            file.Align(0x04);

            paramFormats.element0.SaveHeap(file);
            paramFormats.element1.SaveHeap(file);
            paramFormats.element2.SaveHeap(file);

            for(int i=0; i<shaderCount; i++){ shaders[i].SaveHeap(file); }
            for(int i=0; i<techCount; i++){ techniques[i].SaveHeap(file); }
            
            for(int t=0; t<paramFormats.element0.entries.techniques.Count; t++){
                paramFormats.element0.entries.techniques[t].SaveHeap(file);
            }
            for(int t=0; t<paramFormats.element1.entries.techniques.Count; t++){
                paramFormats.element1.entries.techniques[t].SaveHeap(file);
            }
            for(int t=0; t<paramFormats.element2.entries.techniques.Count; t++){
                paramFormats.element2.entries.techniques[t].SaveHeap(file);
            }
        }

        private ushort GetDefaultShaderIndex()
        {
            
            byte lodIndex = techniques[0].stages.element3.lodIndex;
            ushort featureIndex = lods[lodIndex].featureIndex;
            ushort passIndex = features[featureIndex].passIndex;
            return passes[passIndex].shaderIndex;
        }

        public ulong GetShaderID()
        {
            return shaders[GetDefaultShaderIndex()].shaderID;

            //foreach(Shader s in shaders){
            //    if(s.paramIndices._element0.b.Count > 0){ return s.shaderID; }
            //}
        }

        public ulong GetRenderModeID(){

            return shaders[GetDefaultShaderIndex()].renderModeID;

            foreach(Shader s in shaders){
                if(s.paramIndices._element0.b.Count > 0){ return s.renderModeID; }
            }

            return 0;
        }
    }
}