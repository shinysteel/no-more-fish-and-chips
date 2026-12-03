using NoMoreFishAndChips.Entities;
using NoMoreFishAndChips.Instantiating;
using NoMoreFishAndChips.Networking;
using NoMoreFishAndChips.States;
using PurrNet;
using ShinyOwl.Common;
using ShinyOwl.Common.Structures;
using ShinyOwl.Common.Utils;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Pool;
using EntityId = NoMoreFishAndChips.Entities.EntityId;
using NetworkManager = NoMoreFishAndChips.Networking.NetworkManager;

namespace NoMoreFishAndChips.Environments
{
    public class Raft : GameplayBehaviour, IEntityManagerListener, IPathFindable
    {
        private InstantiateManager _instantiateManager;
        private EntityManager _entityManager;

        private SyncDictionaryWrapper<Vector2Int, RaftTile> _netTiles = new SyncDictionaryWrapper<Vector2Int, RaftTile>(ownerAuth: true);
        private SyncDictionaryWrapper<Vector2Int, Structure> _netStructures = new SyncDictionaryWrapper<Vector2Int, Structure>(ownerAuth: true);

        private Dictionary<Vector2Int, RaftTile> _tiles = new();
        private Dictionary<Vector2Int, Structure> _structures = new();

        public IReadOnlyDictionary<Vector2Int, RaftTile> Tiles => _tiles;
        public IReadOnlyDictionary<Vector2Int, Structure> Structures => _structures;

        private RaftQueries _queries;
        public RaftQueries Queries => _queries;

        public event Action<Vector2Int, RaftTile, RaftTile> OnTileChanged;
        public event Action<Vector2Int, Structure, Structure> OnStructureChanged;

        public const float TileResolution = 1;
        public const float StructureResolution = 2;
        public static readonly Vector2 TileOffset = Vector2.zero;
        public static readonly Vector2 StructureOffset = Vector2.one * 0.5f;

        protected override void Awake()
        {
            base.Awake();

            _instantiateManager = GameManager.Instance.Get<InstantiateManager>();
            _entityManager = GameManager.Instance.Get<EntityManager>();
        }

        public override void InitialiseContext(GameplayContext context)
        {
            base.InitialiseContext(context);

            // Following this, SaveManager will load a RaftSave
            _instantiateManager.RaiseComponentInstantiated(this);

            _queries = new RaftQueries(this);

            foreach (KeyValuePair<Vector2Int, RaftTile> kvp in _netTiles)
            {
                SyncDictionaryChange<Vector2Int, RaftTile> change = new SyncDictionaryChange<Vector2Int, RaftTile>(SyncDictionaryOperation.Added, kvp.Key, kvp.Value);
                HandleNetTilesChanged(change);
            }

            _netTiles.onChanged += HandleNetTilesChanged;

            foreach (KeyValuePair<Vector2Int, Structure> kvp in _netStructures)
            {
                SyncDictionaryChange<Vector2Int, Structure> change = new SyncDictionaryChange<Vector2Int, Structure>(SyncDictionaryOperation.Added, kvp.Key, kvp.Value);
                HandleNetStructuresChanged(change);
            }

            _netStructures.onChanged += HandleNetStructuresChanged;

            _entityManager.AddListener(this);
        }

        protected override void OnDespawned()
        {
            _instantiateManager.RaiseComponentDestroyed(this);

            _queries?.Dispose();

            _netTiles.onChanged -= HandleNetTilesChanged;

            _netStructures.onChanged -= HandleNetStructuresChanged;
             
            _entityManager.RemoveListener(this);
        }

        float IPathFindable.PathResolution => StructureResolution;
        Vector2 IPathFindable.PathOffset => StructureOffset;

        // The structure grid is used for pathfinding
        bool IPathFindable.IsTraversable(Vector2Int structureCell)
        {
            if (_structures.TryGetValue(structureCell, out Structure structure) && !structure.StructureDefinitionData.IsScaffold)
            {
                return false;
            }

            Vector2Int tileCell = _queries.StructureCellToTileCell(structureCell);
            
            if (!_tiles.TryGetValue(tileCell, out RaftTile tile))
            {
                return false;
            }

            return !tile.TileDefinitionData.IsScaffold;
        }

        private void RaiseTileChanged(Vector2Int cell, RaftTile previous, RaftTile current)
        {
            OnTileChanged?.Invoke(cell, previous, current);
        }

        private void RaiseStructureChanged(Vector2Int cell, Structure previous, Structure current)
        {
            OnStructureChanged?.Invoke(cell, previous, current);
        }

        private void HandleNetTilesChanged(SyncDictionaryChange<Vector2Int, RaftTile> change)
        {
            Utils.Network.CacheSyncDictionaryChange(_tiles, change, RaiseTileChanged);
        }

        private void HandleNetStructuresChanged(SyncDictionaryChange<Vector2Int, Structure> change)
        {
            Utils.Network.CacheSyncDictionaryChange(_structures, change, RaiseStructureChanged);
        }

        private RaftTile CreateTile(Vector2Int cell, EntityId tileId, int health, int rotations)
        {
            RaftTile tile = (RaftTile)_entityManager.Spawn(tileId, new SpawnParams() { Position = NetworkManager.HiddenSpawnPosition, Parent = transform });

            tile.EntityHealthLogic.SetHealth(health);
            tile.SetNetCell(cell);
            tile.SetNetRotations(rotations);

            return tile;
        }

        [ServerRpc(requireOwnership: false)]
        public void AddTileScaffoldRpc(Vector2Int cell, EntityId buildId, int buildRotations)
        {
            if (_netTiles.ContainsKey(cell))
            {
                return;
            }

            Entity prefab = _entityManager.GetPrefab(EntityId.ScaffoldRaftTile);
            ScaffoldRaftTile tile = (ScaffoldRaftTile)CreateTile(cell, EntityId.ScaffoldRaftTile, prefab.EntityDefinitionData.EntityHealthSettings.Health, 0);

            tile.SetNetBuildId(buildId);
            tile.SetNetBuildRotations(buildRotations);

            _netTiles.Add(cell, tile);
        }

        [ServerRpc(requireOwnership: false)]
        public void SetTileRpc(Vector2Int cell, EntityId tileId, int health, int rotations)
        {
            if (_netTiles.TryGetValue(cell, out RaftTile previous))
            {
                _entityManager.Despawn(previous);
            }

            RaftTile current = CreateTile(cell, tileId, health, rotations);

            _netTiles[cell] = current;
        }

        private Structure CreateStructure(Vector2Int cell, EntityId structureId, int health, int rotations)
        {
            Structure structure = (Structure)_entityManager.Spawn(structureId, new SpawnParams() { Position = NetworkManager.HiddenSpawnPosition, Parent = transform });

            structure.EntityHealthLogic.SetHealth(health);
            structure.SetNetCell(cell);
            structure.SetNetRotations(rotations);

            return structure;
        }

        [ServerRpc(requireOwnership: false)]
        public void AddStructureScaffoldRpc(Vector2Int cell, EntityId buildId, int buildRotations)
        {
            Structure prefab = (Structure)_entityManager.GetPrefab(buildId);
            BoolGrid shape = prefab.StructureDefinitionData.Shape.GetTransformed(Vector2Int.zero, buildRotations);

            foreach (KeyValuePair<Vector2Int, bool> kvp in shape)
            {
                if (!kvp.Value)
                {
                    continue;
                }

                Vector2Int structureCell = cell + kvp.Key;

                if (_structures.ContainsKey(structureCell))
                {
                    return;
                }
            }

            StructureScaffold structure = (StructureScaffold)CreateStructure(cell, EntityId.StructureScaffold, prefab.EntityDefinitionData.EntityHealthSettings.Health, 0);

            structure.SetNetBuildId(buildId);
            structure.SetNetBuildRotations(buildRotations);

            shape.ForEachTrue((Vector2Int shapeCell) =>
            {
                _netStructures.Add(cell + shapeCell, structure);
            });
        }

        [ServerRpc(requireOwnership: false)]
        public void SetStructureRpc(Vector2Int setCell, EntityId structureId, int health, int rotations)
        {
            Structure setStructure = CreateStructure(setCell, structureId, health, rotations);

            // Determine and despawn overlapping structures
            List<Structure> overlappingStructures = ListPool<Structure>.Get();

            setStructure.Shape.ForEachTrue((Vector2Int shapeCell) =>
            {
                if (_structures.TryGetValue(setCell + shapeCell, out Structure structure) && !overlappingStructures.Contains(structure))
                {
                    overlappingStructures.Add(structure);
                }
            });

            foreach (Structure structure in overlappingStructures)
            {
                _entityManager.Despawn(structure);
            }

            ListPool<Structure>.Release(overlappingStructures);

            setStructure.Shape.ForEachTrue((Vector2Int shapeCell) =>
            {
                _netStructures[setCell + shapeCell] = setStructure;
            });
        }

        void IEntityManagerListener.OnEntityDespawned(Entity entity)
        {
            if (!isOwner)
            {
                return;
            }

            if (entity is RaftTile tile)
            {
                _netTiles.Remove(tile.Cell);

                if (isOwner && _netTiles.Count > 0)
                {
                    DefeatDisconnectedTiles();
                }
            }
            else if (entity is Structure structure)
            {
                structure.Shape.ForEachTrue((Vector2Int cell) =>
                {
                    _netStructures.Remove(structure.Cell + cell);
                });
            }
        }

        private void DefeatDisconnectedTiles()
        {
            List<List<RaftTile>> tileGroups = ListPool<List<RaftTile>>.Get();

            DetermineTileGroups(tileGroups);

            if (tileGroups.Count > 1)
            {
                List<RaftTile> mainGroup = tileGroups
                    .OrderByDescending(group => group.Count)
                    .ThenBy(group => group.Min(tile => tile.Cell.x))
                    .ThenBy(group => group.Min(tile => tile.Cell.y))
                    .First();

                int mainIndex = tileGroups.IndexOf(mainGroup);

                for (int i = 0; i < tileGroups.Count; i++)
                {
                    if (i == mainIndex)
                    {
                        continue;
                    }

                    foreach (RaftTile tile in tileGroups[i])
                    {
                        tile.EntityDefeatLogic.SetIsDefeated(true);
                    }
                }
            }

            foreach (List<RaftTile> group in tileGroups)
            {
                ListPool<RaftTile>.Release(group);
            }

            ListPool<List<RaftTile>>.Release(tileGroups);
        }

        private void DetermineTileGroups(List<List<RaftTile>> tileGroups)
        {
            List<Vector2Int> visitedCells = ListPool<Vector2Int>.Get();

            foreach (RaftTile tile in _netTiles.Values)
            {
                if (visitedCells.Contains(tile.Cell))
                {
                    continue;
                }

                List<RaftTile> group = ListPool<RaftTile>.Get();

                void processCell(Vector2Int cell)
                {
                    if (visitedCells.Contains(cell))
                    {
                        return;
                    }

                    if (!_netTiles.TryGetValue(cell, out RaftTile tile))
                    {
                        return;
                    }

                    visitedCells.Add(cell);

                    if (tile.TileDefinitionData.IsScaffold)
                    {
                        return;
                    }

                    group.Add(tile);

                    for (int i = -1; i <= 1; i += 2)
                    {
                        processCell(cell + new Vector2Int(i, 0));
                        processCell(cell + new Vector2Int(0, i));
                    }
                }

                processCell(tile.Cell);
                
                tileGroups.Add(group);
            }

            ListPool<Vector2Int>.Release(visitedCells);
        }
    }
}