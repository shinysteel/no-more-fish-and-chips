using NoMoreFishAndChips.Entities;
using NoMoreFishAndChips.Networking;
using ShinyOwl.Common;
using ShinyOwl.Common.Utils;
using System;
using System.Buffers;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Pool;
using UnityEngine.UIElements;
using Random = UnityEngine.Random;

namespace NoMoreFishAndChips.Environments
{
    public class RaftQueries
    {
        private Raft _raft;

        // Axes is plural for axis
        private Dictionary<Axis, RaftAxis> _axes = new();

        public IReadOnlyDictionary<Axis, RaftAxis> Axes => _axes;

        private Dictionary<Vector2Int, RaftPerimeterNode> _perimeter = new();

        private Vector2 _tileCellTotal;

        public RaftQueries(Raft raft)
        {
            _raft = raft;

            _axes.Add(Axis.Horizontal, new RaftAxis(_raft, Axis.Horizontal));
            _axes.Add(Axis.Vertical, new RaftAxis(_raft, Axis.Vertical));

            foreach (KeyValuePair<Vector2Int, RaftTile> kvp in _raft.Tiles)
            {
                HandleTileChanged(kvp.Key, null, kvp.Value);
            }

            _raft.OnTileChanged += HandleTileChanged;
        }

        public void Dispose()
        {
            _raft.OnTileChanged -= HandleTileChanged;

            foreach (RaftAxis axis in _axes.Values)
            {
                axis.Dispose();
            }
        }

        private void HandleTileChanged(Vector2Int changeCell, RaftTile previous, RaftTile current)
        {
            if (previous == null && current != null)
            {
                _tileCellTotal += changeCell;
            }
            else if (previous != null && current == null)
            {
                _tileCellTotal -= changeCell;
            }

            void processCell(Vector2Int offset)
            {
                Vector2Int cell = changeCell + offset;

                bool on = OnPerimeter(cell, out RaftTile tile);

                if (on)
                {
                    if (!_perimeter.ContainsKey(cell))
                    {
                        _perimeter.Add(cell, new RaftPerimeterNode(_raft, tile));
                    }
                    else
                    {
                        _perimeter[cell].RefreshOpenDirections();
                    }
                }
                else
                {
                    if (_perimeter.ContainsKey(cell))
                    {
                        _perimeter.Remove(cell);
                    }
                }
            }

            processCell(Vector2Int.zero);

            for (int i = -1; i <= 1; i += 2)
            {
                processCell(new Vector2Int(i, 0));
                processCell(new Vector2Int(0, i));
            }
        }

        // x -> WorldPosition
        public Vector3 TilePositionToWorldPosition(Vector2 position)
        {
            return new Vector3(position.x, 0f, position.y);
        }

        public Vector3 TileCellToWorldPosition(Vector2Int cell)
        {
            return TilePositionToWorldPosition(cell);
        }

        public Vector3 StructurePositionToWorldPosition(Vector2 position)
        {
            return TilePositionToWorldPosition(position * 0.5f - Vector2.one * 0.25f);
        }

        public Vector3 StructureCellToWorldPosition(Vector2Int cell)
        {
            return StructurePositionToWorldPosition(cell);
        }

        // x -> Tile
        public Vector2Int WorldPositionToTileCell(Vector3 position)
        {
            return new Vector2Int(Mathf.RoundToInt(position.x), Mathf.RoundToInt(position.z));
        }

        public Vector2Int StructureCellToTileCell(Vector2Int cell)
        {
            return new Vector2Int(Mathf.FloorToInt(cell.x / 2f), Mathf.FloorToInt(cell.y / 2f));
        }

        // x -> Structure
        public Vector2 TileCellToStructurePosition(Vector2Int cell)
        {
            return cell * 2 + Vector2.one * 0.5f;
        }

        public Vector2Int TileCellToStructureCell(Vector2Int cell)
        {
            return cell * 2;
        }

        public Vector2 WorldPositionToStructurePosition(Vector3 position)
        {
            return new Vector2(position.x * 2f + 0.5f, position.z * 2f + 0.5f);
        }

        public Vector2Int WorldPositionToStructureCell(Vector3 position)
        {
            return new Vector2Int(Mathf.RoundToInt(position.x * 2f + 0.5f), Mathf.RoundToInt(position.z * 2f + 0.5f));
        }

        public Vector3 GetCenterPosition()
        {
            return TilePositionToWorldPosition(_tileCellTotal / _raft.Tiles.Count);
        }

        // Retrieves a random tile that fulfills a predicate
        public bool TryGetRandomTile(Func<RaftTile, bool> predicate, out RaftTile tile)
        {
            tile = null;

            IEnumerable<RaftTile> tiles = _raft.Tiles.Values.Where(tile => predicate(tile));

            int count = tiles.Count();

            if (count == 0)
            {
                return false;
            }

            tile = tiles.ElementAt(Random.Range(0, count));

            return true;
        }

        public bool TryGetClosestTile(Vector3 position, out RaftTile tile)
        {
            tile = null;

            if (_raft.Tiles.Count == 0)
            {
                return false;
            }

            tile = _raft.Tiles.Values.OrderBy(tile => Vector3.Distance(tile.transform.position, position)).First();

            return true;
        }

        // Retrieves a random line
        public bool TryGetRandomLine(out RaftLine line)
        {
            line = null;

            IEnumerable<RaftLine> lines = Enumerable.Empty<RaftLine>();

            foreach (RaftAxis axis in _axes.Values)
            {
                lines = lines.Concat(axis.Lines.Values);
            }

            int count = lines.Count();

            if (count == 0)
            {
                return false;
            }

            line = lines.ElementAt(Random.Range(0, count));
            return true;
        }

        public bool TryGetRandomAdjacentLine(RaftLine targetLine, out RaftLine adjacentLine, out int adjacentDirection)
        {
            adjacentLine = null;
            adjacentDirection = 0;

            List<RaftLine> lines = ListPool<RaftLine>.Get();

            try
            {
                // An index of +1 or -1 means the line is adjacent
                for (int i = -1; i <= 1; i += 2)
                {
                    if (targetLine.RaftAxis.Lines.TryGetValue(targetLine.LineIndex + i, out RaftLine line))
                    {
                        lines.Add(line);
                    }
                }

                if (lines.Count == 0)
                {
                    return false;
                }

                adjacentLine = lines[Random.Range(0, lines.Count)];
                adjacentDirection = adjacentLine.LineIndex < targetLine.LineIndex ? -1 : 1;

                return true;
            }
            finally
            {
                ListPool<RaftLine>.Release(lines);
            }
        }

        // Finds the closest edge to a position
        public bool TryGetClosestEdge(Vector3 position, out RaftEdge closestEdge)
        {
            closestEdge = null;

            List<RaftEdge> edges = ListPool<RaftEdge>.Get();

            try
            {
                void addEdges(IEnumerable<RaftLine> lines)
                {
                    foreach (RaftLine line in lines)
                    {
                        edges.Add(line.MinEdge);
                        edges.Add(line.MaxEdge);
                    }
                }

                addEdges(_axes[Axis.Horizontal].Lines.Values);
                addEdges(_axes[Axis.Vertical].Lines.Values);

                if (edges.Count == 0)
                {
                    return false;
                }

                float closestDistance = float.MaxValue;

                foreach (RaftEdge edge in edges)
                {
                    float distance = Vector3.Distance(position, edge.Node.Tile.transform.position);

                    if (distance < closestDistance)
                    {
                        closestEdge = edge;
                        closestDistance = distance;
                    }
                }

                return true;
            }
            finally
            {
                ListPool<RaftEdge>.Release(edges);
            }
        }

        public bool TryGetClosestPerimeterNode(Vector3 position, Func<RaftPerimeterNode, bool> predicate, out RaftPerimeterNode node)
        {
            node = null;

            if (_perimeter.Count == 0)
            {
                return false;
            }

            node = _perimeter.Values
                .Where(node => predicate(node))
                .OrderBy(node => Vector3.Distance(node.Tile.transform.position, position))
                .FirstOrDefault();

            return node != null;
        }

        // Creates a perimeter node if the given cell is on the perimeter
        private bool OnPerimeter(Vector2Int cell, out RaftTile tile)
        {
            tile = null;

            if (!_raft.Tiles.TryGetValue(cell, out tile))
            {
                return false;
            }

            for (int i = -1; i <= 1; i += 2)
            {
                if (!_raft.Tiles.ContainsKey(tile.Cell + new Vector2Int(i, 0)) || !_raft.Tiles.ContainsKey(tile.Cell + new Vector2Int(0, i)))
                {
                    return true;
                }
            }

            return false;
        }
    }
}