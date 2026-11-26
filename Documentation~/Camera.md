# Camera

`OrbitCamera` is a third-person camera. It orbits a target, follows it smoothly
and pulls in when a wall gets between them. It reads no input itself, so it works
with any input system: the game tells it how to turn.

The namespace is `Essential.Cameras`, plural, so it never shadows
`UnityEngine.Camera`.

## Setup

Add `OrbitCamera` to the camera, assign a **Target**, and feed it look input:

```csharp
using Essential.Cameras;

[SerializeField] private OrbitCamera _camera;

void Update()
{
    Vector2 lookDegrees = ReadLookInput();   // from any input system
    _camera.Look(lookDegrees);               // +x turns right, +y looks up
}
```

Mouse delta is in pixels, so scale it first (around 0.1 to 0.2 degrees per
pixel). A stick is a rate, so multiply it by degrees per second and
`Time.deltaTime`.

Assigning `Target` from code snaps the camera to the new target instead of
easing across the level, which is what you want for a respawn or a character
swap.

## Camera-relative movement

`YawDegrees` is the direction the camera faces. Turn stick or WASD input by it,
so "up" always runs away from the camera:

```csharp
Quaternion cameraYaw = Quaternion.Euler(0f, _camera.YawDegrees, 0f);
Vector3 move = cameraYaw * new Vector3(input.x, 0f, input.y);
```

## Swinging round behind the target

`FollowHeading` eases the camera round behind the way the target is going, once
the player has stopped looking around for a moment. Call it every frame:

```csharp
float speed = velocity.magnitude;
float headingYaw = Mathf.Atan2(velocity.x, velocity.z) * Mathf.Rad2Deg;   // 0 faces +Z
_camera.FollowHeading(headingYaw, speed / maxSpeed);                       // strength 0 to 1
```

- **Strength** scales how hard it swings: full at top speed, gentle at a walk.
  Pass 0 while the target stands still. The camera keeps using the last heading
  it was given, so stopping the calls does not stop the following.
- Any real `Look` input holds the follow off for **Auto Follow Delay Seconds**,
  so the camera never fights the player.
- **Auto Follow Sharpness** sets how quickly it swings round, and **Auto Follow
  Max Degrees Per Second** caps it.

## Framing

`SetFraming` changes how the target is framed on top of the camera's own
settings. Pass a `CameraFraming`, and the camera eases toward it:

```csharp
// Sprinting: pull back 1.5 m, look 1.2 m ahead of the run, widen by 12°.
var sprint = new CameraFraming(
    extraDistanceMeters: 1.5f,
    lookAheadOffset: runDirection * 1.2f,
    extraFieldOfViewDegrees: 12f);

_camera.SetFraming(isSprinting ? sprint : CameraFraming.Default);
```

- **Extra distance** pulls the camera back, or in with a negative value.
- **Look-ahead** moves the point it orbits, in world space, for example ahead of
  where the target is running.
- **Extra field of view** widens the view for a sense of speed. This needs a
  `Camera` on the same object.
- The camera keeps the last framing it was given, so set
  `CameraFraming.Default` to go back to normal. **Framing Sharpness** sets how
  quickly changes ease in; 0 snaps.
- `CameraFraming.Lerp` blends two framings, for example to scale a sprint
  framing with speed.

## Inspector

- **Focus Offset** is the point on the target it orbits, e.g. head height.
- **Distance Meters** and the **Pitch** limits set the default orbit.
- **Follow Sharpness** sets how tightly it trails the target sideways, and
  **Vertical Follow Sharpness** up and down. A lower vertical value smooths out
  jump and step bobbing. 0 snaps.
- **Collision Radius** pulls the camera in when a wall is between it and the
  target; 0 turns this off. Set **Collision Layers** to exclude the target's own
  colliders.

## Notes

- It moves in `LateUpdate`, so move the target in `Update` or earlier.
- Juice shake is applied at render time, so shaking an `OrbitCamera` needs no
  setup.
- It keeps working through a script reload in Play mode.
