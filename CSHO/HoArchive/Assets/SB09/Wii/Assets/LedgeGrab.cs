using System;
using System.ComponentModel;
using System.IO;
using HoArchive;

namespace SB09WiiAsset
{
    public enum LedgeGeometry : byte
    {
        Straight = 0,
        Curve = 1
    }

    public enum LedgeDriveMode : byte
    {
        Fixed = 0,
        SceneObject = 1
    }

    public class Ledge : xBaseAsset
    {
        private const int HeaderSize = 0x38;
        private const int EndpointBytes = 2 * 3 * sizeof(float);
        private readonly byte[] original = new byte[HeaderSize];
        private readonly uint? originalPointOffset;

        public LedgeGeometry LedgeType { get; set; }
        [TypeConverter(typeof(Point3Converter))]
        public float3 Start { get; set; } = new(-1f, 0f, 0f);
        [TypeConverter(typeof(Point3Converter))]
        public float3 End { get; set; } = new(1f, 0f, 0f);
        [TypeConverter(typeof(AssetIDConverter))]
        public ulong CurveUid { get; set; }
        public bool ReverseDirection { get; set; }
        public LedgeDriveMode DriveType { get; set; }
        [TypeConverter(typeof(AssetIDConverter))]
        public ulong DriverUid { get; set; }

        public Ledge()
        {
            baseType = wmlTypeID.Ledge;
            baseFlags = 0x000D;
        }

        public Ledge(MemoryStreamEndian file) : base(LedgePayload.RequireHeader(file, HeaderSize))
        {
            long start = file.Position - 0x10;
            file.Position = start;
            original = file.ReadBytes(checked((int)(file.Length - start)));
            file.Position = start + 0x10;
            LedgeType = (LedgeGeometry)file.ReadByte();
            file.Position = start + 0x18;
            if (LedgeType == LedgeGeometry.Straight)
            {
                uint count = file.ReadUInt32E();
                uint offset = file.ReadUInt32E();
                if (count != 2 || offset < HeaderSize || (offset & 3) != 0 ||
                    (long)offset + EndpointBytes > original.Length)
                    throw new InvalidDataException("A straight Ledge needs two complete XYZ endpoints.");

                originalPointOffset = offset;
                file.Position = start + offset;
                Start = new float3(file);
                End = new float3(file);
            }
            else
            {
                CurveUid = file.ReadUInt64E();
            }

            file.Position = start + 0x20;
            ReverseDirection = file.ReadBool();
            file.Position = start + 0x28;
            DriverUid = file.ReadUInt64E();
            DriveType = (LedgeDriveMode)file.ReadByte();
        }

        public override void Save(MemoryStreamEndian file)
        {
            // Retain reserved bytes and any data beyond the fields this loader edits.
            using var payload = new MemoryStreamEndian(file.endianness);
            payload.Write(original);
            payload.Position = 0;
            base.Save(payload);

            payload.WriteByte((byte)LedgeType);
            payload.Position = 0x18;
            if (LedgeType == LedgeGeometry.Straight)
            {
                uint offset = originalPointOffset ??
                    (uint)((original.Length + 3L) & ~3L);
                payload.WriteE(2u);
                payload.WriteE(offset);
                payload.Position = offset;
                Start.Save(payload);
                End.Save(payload);
            }
            else
            {
                payload.WriteE(CurveUid);
            }

            payload.Position = 0x20;
            payload.WriteE(ReverseDirection);
            payload.Position = 0x28;
            payload.WriteE(DriverUid);
            payload.WriteByte((byte)DriveType);
            file.Write(payload.ToArray());
        }
    }

    public class LedgeGrab : xBaseAsset
    {
        private const int HeaderSize = 0x28;
        private const int EventLinkSize = 0x28;
        private readonly byte[] climbablePadding = new byte[3];
        private readonly byte[] headerPadding = new byte[4];
        private readonly byte[] beforeLinks = Array.Empty<byte>();
        private readonly uint originalLinkOffset = HeaderSize;

        [TypeConverter(typeof(AssetIDConverter))]
        public ulong LedgeUid { get; set; }
        public bool Climbable { get; set; } = true;
        [TypeConverter(typeof(ExpandableObjectConverter))]
        public LinkAsset EventLinksNew { get; set; } = new();

        public LedgeGrab()
        {
            baseType = wmlTypeID.LedgeGrab;
            baseFlags = 0x000D;
        }

        public LedgeGrab(MemoryStreamEndian file) : base(LedgePayload.RequireHeader(file, HeaderSize))
        {
            long start = file.Position - 0x10;
            LedgeUid = file.ReadUInt64E();
            Climbable = file.ReadBool();
            climbablePadding = file.ReadBytes(3);
            uint count = file.ReadUInt32E();
            originalLinkOffset = file.ReadUInt32E();
            headerPadding = file.ReadBytes(4);

            if (count == 0)
            {
                beforeLinks = file.ReadBytes(checked((int)(file.Length - file.Position)));
                return;
            }

            CheckEventLinks(file, start, count, originalLinkOffset);
            file.Position = start + HeaderSize;
            beforeLinks = file.ReadBytes(checked((int)(originalLinkOffset - HeaderSize)));

            // CSHO's LinkAsset pointer reader uses absolute positions in its input stream.
            if (start == 0)
            {
                file.Position = 0x1C;
                EventLinksNew = new LinkAsset(file);
            }
            else
            {
                file.Position = start;
                using var payload = file.NewStreamFromHere();
                payload.Position = 0x1C;
                EventLinksNew = new LinkAsset(payload);
            }
        }

        public override void Save(MemoryStreamEndian file)
        {
            // Write into an asset-relative stream for the shared LinkAsset fixups.
            using var payload = new MemoryStreamEndian(file.endianness);
            base.Save(payload);
            payload.WriteE(LedgeUid);
            payload.WriteE(Climbable);
            payload.Write(climbablePadding);
            EventLinksNew.Update();

            if (EventLinksNew.EventLinksArray.count == 0)
            {
                payload.WriteE(0u);
                payload.WriteE(originalLinkOffset);
                payload.Write(headerPadding);
                payload.Write(beforeLinks);
            }
            else
            {
                EventLinksNew.Save(payload);
                payload.Write(headerPadding);
                payload.Write(beforeLinks);
                EventLinksNew.SaveHeap(payload);
            }

            file.Write(payload.ToArray());
        }

        private static void CheckEventLinks(MemoryStreamEndian file, long start, uint count, uint offset)
        {
            long length = file.Length - start;
            long previous = offset + (long)count * EventLinkSize;
            if (offset < HeaderSize || (offset & 7) != 0 || previous > length)
                throw new InvalidDataException("LedgeGrab event links extend outside the payload.");

            for (uint i = 0; i < count; i++)
            {
                file.Position = start + offset + (long)i * EventLinkSize + 4;
                uint source = file.ReadUInt32E();
                file.Position += 4;
                uint destination = file.ReadUInt32E();
                if (source < previous || destination < source || destination > length)
                    throw new InvalidDataException("LedgeGrab event arguments extend outside the ordered heap.");
                previous = destination;
            }
        }
    }

    internal static class LedgePayload
    {
        internal static MemoryStreamEndian RequireHeader(MemoryStreamEndian file, int size)
        {
            if (file.Length - file.Position < size)
                throw new InvalidDataException("Truncated ledge asset header.");
            return file;
        }
    }
}
