using System.Collections.Generic;
using UnityEngine;
using Utilities;

namespace SceneTransition
{
    public class StartLocationManager : Singleton<StartLocationManager>
    {
        [SerializeField] private List<StartPoint> startPoints = new List<StartPoint>();

        protected override void AwakeSingleton()
        {
        }

        public Transform GetTransform(SceneLocation from)
        {
            StartPoint point = startPoints.Find(x => x.enterFrom == from);
            return point.spawnPoint;
        }
    }
}
