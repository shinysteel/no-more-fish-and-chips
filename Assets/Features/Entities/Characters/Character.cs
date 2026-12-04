using NoMoreFishAndChips.Environments;
using NoMoreFishAndChips.Hitboxes;
using NoMoreFishAndChips.States;
using PrimeTween;
using PurrNet;
using UnityEngine;

namespace NoMoreFishAndChips.Entities
{
    public abstract class Character : Entity
    {
        public CharacterModel CharacterModel => (CharacterModel)_entityModel;

        public CharacterDefinitionData CharacterDefinitionData => (CharacterDefinitionData)_entityDefinitionData;

        public CharacterPhysicsLogic CharacterPhysicsLogic => (CharacterPhysicsLogic)EntityPhysicsLogic;
        public CharacterRagdollLogic CharacterRagdollLogic => GetLogic<CharacterRagdollLogic>();
        public CharacterActLogic CharacterActLogic => GetLogic<CharacterActLogic>();
        public CharacterNavigateLogic CharacterNavigateLogic => GetLogic<CharacterNavigateLogic>(); 

        protected override EntityLogicFactory CreateLogicFactory()
        {
            return new CharacterLogicFactory();
        }

        protected override void OnInitializeModules()
        {
            base.OnInitializeModules();

            CharacterLogicFactory factory = (CharacterLogicFactory)_logicFactory;

            AddLogic(typeof(CharacterRagdollLogic), factory.CreateRagdollLogic(this));
            AddLogic(typeof(CharacterActLogic), factory.CreateActLogic(this));
            AddLogic(typeof(CharacterNavigateLogic), factory.CreateNavigateLogic(this));
        }

        protected override void HitLocal(Hit hit, Vector3 direction)
        {
            base.HitLocal(hit, direction);

            if (isFullySpawned)
            {
                CharacterActLogic.ChangePoise(-hit.PoiseDamage);
            }
        }

        public Vector2 DetermineTargetPosition()
        {
            // Find the closest perimeter node. Note: there is a scenario where all remaining tiles are 'defeated'
            if (!_context.Raft.Queries.TryGetClosestPerimeterNode(transform.position, (RaftPerimeterNode node) => !node.Tile.EntityDefeatLogic.IsDefeated, out RaftPerimeterNode node))
            {
                return Vector2.zero;
            }

            // Find the closest side
            float closestDistance = Mathf.Infinity;
            Vector3 closestDirection3d = Vector3.zero;

            foreach (Vector3 direction in node.OpenDirections)
            {
                Vector3 position = node.Tile.transform.position;
                position.y = transform.position.y;
                position += direction * 0.5f;
                float distance = Vector3.Distance(position, transform.position);

                if (distance < closestDistance)
                {
                    closestDistance = distance;
                    closestDirection3d = direction;
                }
            }

            // Approach from that side
            Vector3 targetPosition = _context.Raft.Queries.TileCellToWorldPosition(node.Tile.Cell);
            targetPosition += closestDirection3d * 0.5f;
            targetPosition += closestDirection3d * CharacterPhysicsLogic.CapsuleCollider.radius;

            // Add some perpendicular randomness
            Vector2Int closestDirection2d = new Vector2Int((int)closestDirection3d.x, (int)closestDirection3d.z);
            Vector2Int targetCell = node.Tile.Cell + closestDirection2d;
            Vector3 perpendicularDirection3d = Vector3.Cross(closestDirection3d, Vector3.up);
            Vector2Int perpendicularDirection2d = new Vector2Int((int)perpendicularDirection3d.x, (int)perpendicularDirection3d.z);

            float perpendicularMin = !_context.Raft.Tiles.ContainsKey(targetCell - perpendicularDirection2d) ? -0.5f : -0.5f + CharacterPhysicsLogic.CapsuleCollider.radius;
            float perpendicularMax = !_context.Raft.Tiles.ContainsKey(targetCell + perpendicularDirection2d) ? 0.5f : 0.5f - CharacterPhysicsLogic.CapsuleCollider.radius;

            perpendicularMin = Mathf.Min(perpendicularMin, 0f);
            perpendicularMax = Mathf.Max(perpendicularMax, 0f);

            targetPosition += perpendicularDirection3d * Random.Range(perpendicularMin, perpendicularMax);

            return _context.Raft.Queries.WorldPositionToStructurePosition(targetPosition);
        }
    }

    public abstract class Character<T> : Character where T : EntityDefinitionData
    {
        public T DefinitionData => (T)_entityDefinitionData;
    }
}