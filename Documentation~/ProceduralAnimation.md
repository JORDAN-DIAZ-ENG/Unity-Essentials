# Procedural Animation

`Essential.ProceduralAnimation` contains small building blocks for animating a rig in
code. It needs no Animator and has no opinions about your skeleton.

```csharp
using Essential.ProceduralAnimation;

// Read once from the bind pose. The limb must be bent so the bend side is known.
var leftLeg = new TwoBoneIkChain(thigh, shank, foot);

void LateUpdate()
{
    Vector3 knee = hip.position + transform.forward;   // where the knee points
    leftLeg.Solve(footTarget, knee);                   // rotates thigh and shank
}
```

- **`TwoBoneIk.Solve`** is the math on its own: positions in, elbow and wrist out.
  Out-of-reach targets give a limb stretched straight toward them, with the
  elbow kept on the pole side so it never flips.
- **`TwoBoneIkChain`** rotates only the upper and lower bones. Orient the end bone
  (hand, foot) yourself, for example with a `BoneAim`.
- **`BoneAim`** remembers how a bone sat against a frame in the bind pose. Later,
  `RotationFor(forward, up)` returns the rotation that keeps that relationship,
  whatever local axes the bone uses.
- For dangling limbs and trailing hands, use Core's
  [`Vector3Spring`](Core.md#maths).

Run these in `LateUpdate`, after whatever moved the character.

