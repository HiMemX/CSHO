using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using HoArchive;

namespace SB09WiiAsset
{
    public class MovePoint : xBaseAsset
    {
        private const int HeaderSize = 0x50;
        private const int EventLinkSize = 0x28;
        private byte speedPad29;
        private ushort speedPad2A;

        [TypeConverter(typeof(ExpandableObjectConverter))]
        public float3 Pos { get; set; } = new();
        public ushort Weight { get; set; } = 100;
        public ushort flags { get; set; } = 1;
        public float delay { get; set; }
        public float PathVariance { get; set; }
        public byte SpeedMode { get; set; }
        public float StartSpeed { get; set; } = 1f;
        public float Acceleration { get; set; }
        public float TargetSpeed { get; set; } = 1f;
        public float Deceleration { get; set; }
        public float EndSpeed { get; set; } = 1f;
        public List<ulong> Connections { get; set; } = new();
        public uint ConnectionCount { get; private set; }
        [TypeConverter(typeof(ExpandableObjectConverter))]
        public LinkAsset EventLinksNew { get; set; } = new();

        public MovePoint()
        {
            baseType = wmlTypeID.MovePoint;
            baseFlags = 9;
        }

        public MovePoint(MemoryStreamEndian file) : base(CheckHeader(file))
        {
            Pos = new float3(file);
            Weight = file.ReadUInt16E();
            flags = file.ReadUInt16E();
            delay = file.ReadFloat32E();
            PathVariance = file.ReadFloat32E();
            SpeedMode = file.ReadByte();
            speedPad29 = file.ReadByte();
            speedPad2A = file.ReadUInt16E();
            StartSpeed = file.ReadFloat32E();
            Acceleration = file.ReadFloat32E();
            TargetSpeed = file.ReadFloat32E();
            Deceleration = file.ReadFloat32E();
            EndSpeed = file.ReadFloat32E();

            uint count = ConnectionCount = file.ReadUInt32E();
            uint offset = file.ReadUInt32E();
            CheckTable(file, count, offset, 8);
            uint eventCount = file.ReadUInt32E();
            uint eventOffset = file.ReadUInt32E();
            CheckTable(file, eventCount, eventOffset, EventLinkSize);
            file.Position -= 8;
            CheckEventParameters(file, eventCount, eventOffset);
            EventLinksNew = new LinkAsset(file);

            if (count != 0)
            {
                file.Jump(offset);
                for (uint i = 0; i < count; i++)
                    Connections.Add(file.ReadUInt64E());
                file.Return();
            }
        }

        public override void Update(TOCEntry entry)
        {
            base.Update(entry);
            UpdateConnections();
        }

        private void UpdateConnections()
        {
            ConnectionCount = (uint)Connections.Count;
            EventLinksNew.Update();
        }

        public override void Save(MemoryStreamEndian file)
        {
            UpdateConnections();
            base.Save(file);
            Pos.Save(file);
            file.WriteE(Weight);
            file.WriteE(flags);
            file.WriteE(delay);
            file.WriteE(PathVariance);
            file.WriteByte(SpeedMode);
            file.WriteByte(speedPad29);
            file.WriteE(speedPad2A);
            file.WriteE(StartSpeed);
            file.WriteE(Acceleration);
            file.WriteE(TargetSpeed);
            file.WriteE(Deceleration);
            file.WriteE(EndSpeed);
            file.WriteE(ConnectionCount);
            file.WriteE((uint)HeaderSize);
            EventLinksNew.Save(file);
            foreach (ulong connection in Connections)
                file.WriteE(connection);
            EventLinksNew.SaveHeap(file);
        }

        private static MemoryStreamEndian CheckHeader(MemoryStreamEndian file)
        {
            if (file.Length - file.Position < HeaderSize)
                throw new InvalidDataException("Truncated MovePoint header.");
            return file;
        }

        private static void CheckEventParameters(MemoryStreamEndian file, uint count, uint offset)
        {
            if (count == 0)
                return;

            long returnPosition = file.Position;
            long previous = offset + (long)count * EventLinkSize;
            for (uint i = 0; i < count; i++)
            {
                file.Position = offset + (long)i * EventLinkSize + 4;
                uint source = file.ReadUInt32E();
                file.Position += 4;
                uint destination = file.ReadUInt32E();
                // CSHO bounds each event argument by the next argument's position.
                if (source < previous || destination < source || destination > file.Length)
                    throw new InvalidDataException("MovePoint event parameters outside the ordered heap.");
                previous = destination;
            }
            file.Position = returnPosition;
        }

        private static void CheckTable(MemoryStreamEndian file, uint count, uint offset, int stride)
        {
            if (count != 0 && (offset < HeaderSize || offset + (long)count * stride > file.Length))
                throw new InvalidDataException("MovePoint table outside the asset.");
        }
    }
}
