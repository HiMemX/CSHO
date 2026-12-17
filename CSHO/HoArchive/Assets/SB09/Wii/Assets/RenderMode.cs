using System.Collections.Generic;

namespace SB09WiiAsset{
    public class RenderMode : Asset.AssetEntity{
        public sbyte spaceLayer {get;set;} = -1;
        public sbyte sortOrder {get;set;} = 0;
        public byte renderStateCount {get;set;}= 0;
        public byte pad {get;set;} = 0;

        public List<RenderState> states {get;set;} = new();


        public RenderMode(){
        }

        public RenderMode(HoArchive.MemoryStreamEndian file)
        {
            spaceLayer = file.ReadSByte();
            sortOrder = file.ReadSByte();
            renderStateCount = file.ReadByte();
            pad = file.ReadByte();

            for(int i=0; i<renderStateCount; i++)
            {
                states.Add(new RenderState(file));
            }
        }

        public override void Update(HoArchive.TOCEntry entry)
        {
            renderStateCount = (byte)states.Count;
        }

        public override void Save(HoArchive.MemoryStreamEndian file)
        {
            file.WriteE(spaceLayer);
            file.WriteE(sortOrder);
            file.WriteE(renderStateCount);
            file.WriteE(pad);

            foreach(RenderState state in states) state.Save(file);
        }
    }
}