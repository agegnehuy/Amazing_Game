using UnityEngine;

namespace RoadSafetyLearningGame.Level1
{
    public sealed class Level1PlayerCollisionRelay : MonoBehaviour
    {
        [SerializeField] private TrafficLightLevelController controller;

        public void Configure(TrafficLightLevelController value)
        {
            controller = value;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (controller != null && other.GetComponentInParent<Level1TrafficVehicle>() != null)
            {
                controller.NotifyVehicleCollision();
            }
        }
    }
}
