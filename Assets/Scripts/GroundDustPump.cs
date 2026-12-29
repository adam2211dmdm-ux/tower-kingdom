// GroundDustPump.cs — one component on the dust pool root. The pool has to animate whether or not
// any unit is emitting: a puff made by an impact outlives the unit that made it, and an effect that
// freezes mid-air because nothing is left to update it is worse than no effect.
using UnityEngine;

public class GroundDustPump : MonoBehaviour
{
    void LateUpdate() { GroundDust.Tick(); }
}
