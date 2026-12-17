using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using HoArchive;

namespace SB09WiiAsset
{
    public class WallNet : xBaseAsset
    {
        private const int HeaderSize = 0x50;
        private const uint UnfixedPointer = 0xCDCDCDCD;
        private readonly uint[] pointerWords =
        {
            UnfixedPointer, UnfixedPointer, UnfixedPointer, UnfixedPointer, UnfixedPointer, UnfixedPointer
        };

        public int numBoundEdges { get; set; }
        public float upperYTol { get; set; } = 1f;
        public float lowerYTol { get; set; } = 1f;
        public uint flags { get; set; } = 1;
        public List<Bound> Bounds { get; set; } = new();
        public List<float3> Vertices { get; set; } = new();
        public List<Edge> Edges { get; set; } = new();
        public List<Triangle> Triangles { get; set; } = new();
        public List<TriangleConnection> Connections { get; set; } = new();

        public int AssetSize { get; private set; } = HeaderSize;
        public int BoundCount { get; private set; }
        public int VertexCount { get; private set; }
        public int EdgeCount { get; private set; }
        public int TriangleCount { get; private set; }
        public int ShortestPathSizePerTriangle { get; private set; }
        public List<ShortestPathRow> ShortestPathRows { get; set; } = new();
        private readonly byte[] trailingBytes = Array.Empty<byte>();
        private readonly int emptyRoutingWidth;

        public WallNet()
        {
            baseType = wmlTypeID.WallNet;
        }

        public WallNet(MemoryStreamEndian file) : base(CheckHeader(file))
        {
            int declaredSize = file.ReadInt32E();
            int boundCount = file.ReadInt32E();
            int vertexCount = file.ReadInt32E();
            int edgeCount = file.ReadInt32E();
            numBoundEdges = file.ReadInt32E();
            int triangleCount = file.ReadInt32E();
            AssetSize = declaredSize;
            BoundCount = boundCount;
            VertexCount = vertexCount;
            EdgeCount = edgeCount;
            TriangleCount = triangleCount;
            upperYTol = file.ReadFloat32E();
            lowerYTol = file.ReadFloat32E();
            flags = file.ReadUInt32E();
            for (int i = 0; i < 5; i++)
                pointerWords[i] = file.ReadUInt32E();
            ShortestPathSizePerTriangle = file.ReadInt32E();
            if (triangleCount == 0)
                emptyRoutingWidth = ShortestPathSizePerTriangle;
            pointerWords[5] = file.ReadUInt32E();

            long pathLength = (long)triangleCount * ShortestPathSizePerTriangle;
            long arraysLength = 4L * boundCount + 12L * vertexCount + 8L * edgeCount
                + 12L * triangleCount + pathLength;
            if (boundCount < 0 || vertexCount < 0 || edgeCount < 0 ||
                triangleCount < 0 || ShortestPathSizePerTriangle < 0 ||
                numBoundEdges < 0 || numBoundEdges > edgeCount ||
                arraysLength > file.Length - file.Position)
                throw new InvalidDataException("WallNet count or array length outside the asset.");
            if (declaredSize != AlignSize(HeaderSize + file.Length - file.Position))
                throw new InvalidDataException("WallNet declared size does not match the payload.");

            for (int i = 0; i < boundCount; i++)
                Bounds.Add(new Bound(file));
            for (int i = 0; i < vertexCount; i++)
                Vertices.Add(new float3(file));
            for (int i = 0; i < edgeCount; i++)
                Edges.Add(new Edge(file));
            for (int i = 0; i < triangleCount; i++)
                Triangles.Add(new Triangle(file));
            for (int i = 0; i < triangleCount; i++)
                Connections.Add(new TriangleConnection(file));
            for (int i = 0; i < triangleCount; i++)
                ShortestPathRows.Add(new ShortestPathRow(file, ShortestPathSizePerTriangle));
            trailingBytes = file.ReadBytes(checked((int)(file.Length - file.Position)));
        }

        public override void Update(TOCEntry entry)
        {
            base.Update(entry);
            UpdateLayout();
        }

        private void UpdateLayout()
        {
            if (numBoundEdges < 0 || numBoundEdges > Edges.Count)
                throw new InvalidDataException("WallNet boundary edge count outside the edge array.");
            if (Connections.Count != Triangles.Count || ShortestPathRows.Count != Triangles.Count)
                throw new InvalidDataException("WallNet triangles, connections and routing data disagree.");

            int width = ShortestPathRows.Count == 0 ? emptyRoutingWidth : ShortestPathRows[0].PackedChoices.Count;
            foreach (ShortestPathRow row in ShortestPathRows)
                if (row.PackedChoices.Count != width)
                    throw new InvalidDataException("WallNet routing rows must have the same width.");
            ShortestPathSizePerTriangle = width;
            BoundCount = Bounds.Count;
            VertexCount = Vertices.Count;
            EdgeCount = Edges.Count;
            TriangleCount = Triangles.Count;
            AssetSize = AlignSize(HeaderSize + 4L * BoundCount + 12L * VertexCount + 8L * EdgeCount
                + (12L + width) * TriangleCount + trailingBytes.Length);
        }

        public override void Save(MemoryStreamEndian file)
        {
            UpdateLayout();
            base.Save(file);
            file.WriteE(AssetSize);
            file.WriteE(BoundCount);
            file.WriteE(VertexCount);
            file.WriteE(EdgeCount);
            file.WriteE(numBoundEdges);
            file.WriteE(TriangleCount);
            file.WriteE(upperYTol);
            file.WriteE(lowerYTol);
            file.WriteE(flags);
            for (int i = 0; i < 5; i++)
                file.WriteE(pointerWords[i]);
            file.WriteE(ShortestPathSizePerTriangle);
            file.WriteE(pointerWords[5]);

            foreach (Bound bound in Bounds)
                bound.Save(file);
            foreach (float3 vertex in Vertices)
                vertex.Save(file);
            foreach (Edge edge in Edges)
                edge.Save(file);
            foreach (Triangle triangle in Triangles)
                triangle.Save(file);
            foreach (TriangleConnection connection in Connections)
                connection.Save(file);
            foreach (ShortestPathRow row in ShortestPathRows)
                row.Save(file);
            file.Write(trailingBytes, 0, trailingBytes.Length);
        }

        private static MemoryStreamEndian CheckHeader(MemoryStreamEndian file)
        {
            if (file.Length - file.Position < HeaderSize)
                throw new InvalidDataException("Truncated WallNet header.");
            return file;
        }

        private static int AlignSize(long size)
        {
            return checked((int)((size + 3) & ~3L));
        }

        [TypeConverter(typeof(ExpandableObjectConverter))]
        public class ShortestPathRow
        {
            // One packed routing row per triangle, in triangle order.
            public List<byte> PackedChoices { get; set; } = new();

            public ShortestPathRow() { }

            internal ShortestPathRow(MemoryStreamEndian file, int width)
            {
                PackedChoices.AddRange(file.ReadBytes(width));
            }

            internal void Save(MemoryStreamEndian file)
            {
                foreach (byte value in PackedChoices)
                    file.WriteByte(value);
            }
        }

        public class Bound
        {
            public byte firstVertex { get; set; }
            public byte verticesNum { get; set; }
            public byte minZVertex { get; set; }
            public byte maxZVertex { get; set; }

            public Bound() { }

            public Bound(MemoryStreamEndian file)
            {
                firstVertex = file.ReadByte();
                verticesNum = file.ReadByte();
                minZVertex = file.ReadByte();
                maxZVertex = file.ReadByte();
            }

            public void Save(MemoryStreamEndian file)
            {
                file.WriteByte(firstVertex);
                file.WriteByte(verticesNum);
                file.WriteByte(minZVertex);
                file.WriteByte(maxZVertex);
            }
        }

        public class Edge
        {
            public byte srcVertex { get; set; }
            public byte dstVertex { get; set; }
            public ushort flags { get; set; }
            public float lengthXZ { get; set; }

            public Edge() { }

            public Edge(MemoryStreamEndian file)
            {
                srcVertex = file.ReadByte();
                dstVertex = file.ReadByte();
                flags = file.ReadUInt16E();
                lengthXZ = file.ReadFloat32E();
            }

            public void Save(MemoryStreamEndian file)
            {
                file.WriteByte(srcVertex);
                file.WriteByte(dstVertex);
                file.WriteE(flags);
                file.WriteE(lengthXZ);
            }
        }

        public class Triangle
        {
            public ushort edge0 { get; set; }
            public ushort edge1 { get; set; }
            public ushort edge2 { get; set; }
            public ushort flags { get; set; }

            public Triangle() { }

            public Triangle(MemoryStreamEndian file)
            {
                edge0 = file.ReadUInt16E();
                edge1 = file.ReadUInt16E();
                edge2 = file.ReadUInt16E();
                flags = file.ReadUInt16E();
            }

            public void Save(MemoryStreamEndian file)
            {
                file.WriteE(edge0);
                file.WriteE(edge1);
                file.WriteE(edge2);
                file.WriteE(flags);
            }
        }

        public class TriangleConnection
        {
            public byte neighbor0 { get; set; } = 0xFF;
            public byte neighbor1 { get; set; } = 0xFF;
            public byte neighbor2 { get; set; } = 0xFF;
            public byte extraData { get; set; }

            public TriangleConnection() { }

            public TriangleConnection(MemoryStreamEndian file)
            {
                neighbor0 = file.ReadByte();
                neighbor1 = file.ReadByte();
                neighbor2 = file.ReadByte();
                extraData = file.ReadByte();
            }

            public void Save(MemoryStreamEndian file)
            {
                file.WriteByte(neighbor0);
                file.WriteByte(neighbor1);
                file.WriteByte(neighbor2);
                file.WriteByte(extraData);
            }
        }
    }
}
