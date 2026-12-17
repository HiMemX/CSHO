using System;
using System.ComponentModel;
using HoArchive;

namespace SB09WiiAsset;

public class RenderState
{
    public enRenderStateID id {get;set;} = enRenderStateID.GX_BLEND_MODE;
    public ushort priority {get;set;} = 1;
    [TypeConverter(typeof(UIntConverter))]
    public uint rawValue {get;set;} = 0;

    public float floatValue {get {return GetFloat(); } set {SetFloat(value);}}

    public RenderState(){}

    public RenderState(MemoryStreamEndian file)
    {
        id = (enRenderStateID)file.ReadUInt16E();
        priority = file.ReadUInt16();
        rawValue = file.ReadUInt32E();
    }

    public float GetFloat() => BitConverter.UInt32BitsToSingle(rawValue);

    public void SetFloat(float f) {rawValue = BitConverter.SingleToUInt32Bits(f); }

    public void Save(MemoryStreamEndian file)
    {
        file.WriteE((ushort)id);
        file.WriteE(priority);
        file.WriteE(rawValue);
    }
}