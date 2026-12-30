using UnityEngine;

namespace TrackSmith.Studio
{
    public sealed class DriveSession
    {
        readonly CarControlScript car;
        readonly Rigidbody motor;
        readonly Camera view;
        readonly CircuitRoad road;
        public bool RoadBelow { get; private set; }
        Vector3 start;
        Quaternion facing;
        public float Speed => new Vector2(motor.linearVelocity.x, motor.linearVelocity.z).magnitude * 3.6f;
        public bool Fallen => motor.position.y < -4f;

        public DriveSession(CarControlScript source, Camera camera, CircuitRoad track)
        {
            car = source;
            motor = car.sphereRB;
            view = camera;
            road = track;
        }

        public void Begin(CircuitReport report)
        {
            Knot[] path = report.centre;
            float radius = motor.GetComponent<SphereCollider>().radius;
            start = CircuitRoad.World(path[0]) + Vector3.up * (radius + 0.02f);
            facing = Quaternion.LookRotation(CircuitRoad.World(path[1]) - CircuitRoad.World(path[path.Length-1]));
            view.orthographic = false;
            view.fieldOfView = 62f;
            Reset();
        }

        public void Reset()
        {
            // CarControlScript detaches the sphere in Start, so reset both transforms.
            car.transform.SetPositionAndRotation(start, facing);
            motor.transform.SetPositionAndRotation(start, Quaternion.identity);
            car.gameObject.SetActive(true);
            motor.gameObject.SetActive(true);
            motor.position = start;
            motor.rotation = Quaternion.identity;
            motor.linearVelocity = Vector3.zero;
            motor.angularVelocity = Vector3.zero;
            Physics.SyncTransforms();
            motor.WakeUp();
            Follow();
        }

        public void Follow()
        {
            RoadBelow = Physics.Raycast(car.transform.position, -car.transform.up, out RaycastHit hit,
                car.groundCheckDistance, car.groundLayer) && road.IsRoad(hit.collider);
            Vector3 forward = car.transform.forward;
            Vector3 p = motor.position;
            view.transform.position = p - forward * 10.6f + Vector3.up * 6.5f;
            view.transform.LookAt(p + forward * 7.5f, Vector3.up);
        }

        public void Stop()
        {
            motor.gameObject.SetActive(false);
            car.gameObject.SetActive(false);
        }
    }
}
