using System;
using System.Collections.Generic;
using VRage.ModAPI;
using VRageMath;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.models
{
    public class CthEntity
    {
        public string Name { get; set; }
        public Vector3D Position { get; set; }
        public Action Close { get; }

        // Constructors

        public CthEntity(
            string name,
            Vector3D position,
            Action close = null
        ) {
            Name = name;
            Position = position;
            Close = close;
        }

        // Methods

        // Static methods to convert from IMyEntity to CthEntity

        public static CthEntity FromMyEntity(
            IMyEntity entity
        ) {
            var cthEntity = new CthEntity(entity.Name, entity.GetPosition(), entity.Close);
            return cthEntity;
        }

        public static List<CthEntity> FromMyEntities(
            IEnumerable<IMyEntity> entities
        ) {
            var cthEntities = new List<CthEntity>();
            foreach (var entity in entities)
            {
                var cthEntity = FromMyEntity(entity);
                cthEntities.Add(cthEntity);
            }

            return cthEntities;
        }
    }
}