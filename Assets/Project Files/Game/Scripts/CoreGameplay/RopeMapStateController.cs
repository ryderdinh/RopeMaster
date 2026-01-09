using UnityEngine;
using System;
using Obi;
using Sirenix.OdinInspector;
using Cysharp.Threading.Tasks;

#region DATA STRUCTS

[Serializable]
public class RopeMapState
{
    public RopeState[] ropes;
    public PegState[] pegs;
}

[Serializable]
public class RopeState
{
    public ObiRope rope;
    public float restLength;
    public Vector3[] particleWorldPositions;
}

[Serializable]
public class PegState
{
    public RopeTangledPeg peg;
    public RopeTangledPegSlot slot;
    public Vector3 worldPosition;
    public Quaternion worldRotation;
}

#endregion

public class RopeMapStateController : MonoBehaviour
{
    [Header("References")]
    public ObiSolver solver;
    public RopeController[] ropeControllers;
    public RopeTangledPeg[] pegs;

    [Header("Restore Settings")]
    [Range(0.1f, 1f)]
    public float restoreStrength = 0.6f;

    [Range(1, 5)]
    public int restoreSteps = 3;

    [ShowInInspector, ReadOnly]
    private RopeMapState cachedState;

    // ======================================================
    // ODIN BUTTONS
    // ======================================================

    [Button("CAPTURE MAP STATE", ButtonSizes.Large)]
    public void CaptureMap()
    {
        cachedState = new RopeMapState();

        // ---------- PEGS ----------
        cachedState.pegs = new PegState[pegs.Length];
        for (int i = 0; i < pegs.Length; i++)
        {
            cachedState.pegs[i] = new PegState
            {
                peg = pegs[i],
                slot = pegs[i].currentSlot,
                worldPosition = pegs[i].transform.position,
                worldRotation = pegs[i].transform.rotation
            };
        }

        // ---------- ROPES ----------
        cachedState.ropes = new RopeState[ropeControllers.Length];

        for (int i = 0; i < ropeControllers.Length; i++)
        {
            var rope = ropeControllers[i].rope;
            var solverInstance = rope.solver;
            var indices = rope.solverIndices;

            var state = new RopeState
            {
                rope = rope,
                restLength = rope.restLength,
                particleWorldPositions = new Vector3[rope.activeParticleCount]
            };

            for (int p = 0; p < rope.activeParticleCount; p++)
            {
                int solverIndex = indices[p];
                state.particleWorldPositions[p] =
                    solverInstance.transform.TransformPoint(
                        solverInstance.positions[solverIndex]
                    );
            }

            cachedState.ropes[i] = state;
        }

        Debug.Log("[MAP] Capture completed");
    }

    [Button("RESTORE MAP STATE", ButtonSizes.Large)]
    public void RestoreMap()
    {
        if (cachedState == null)
        {
            Debug.LogWarning("[MAP] No cached state");
            return;
        }

        RestoreMapAsync().Forget();
    }

    // ======================================================
    // RESTORE CORE (UNITASK)
    // ======================================================

    private async UniTaskVoid RestoreMapAsync()
    {
        // for (int i = 0; i < ropeControllers.Length; i++)
        // {
        //     ropeControllers[i].Pause();
        // }
        
        // 0. Stop solver
        solver.enabled = false;
        await UniTask.Yield(PlayerLoopTiming.FixedUpdate);

        // ==================================================
        // 1. RESTORE PEGS (PHẢI TRƯỚC ROPE)
        // ==================================================
        for (int i = 0; i < cachedState.pegs.Length; i++)
        {
            var pegState = cachedState.pegs[i];
            var peg = pegState.peg;

            // Reset physics (ORDER IS IMPORTANT)
            peg.rb.isKinematic = false;
            peg.rb.velocity = Vector3.zero;
            peg.rb.angularVelocity = Vector3.zero;

            // Clear slot
            if (peg.currentSlot != null)
                peg.currentSlot.currentPeg = null;

            peg.currentSlot = null;

            // Teleport near slot
            peg.transform.SetPositionAndRotation(
                pegState.worldPosition,
                pegState.worldRotation
            );

            // Gameplay-correct attach
            if (pegState.slot != null)
                peg.DockInSlot(pegState.slot);
        }

        await UniTask.Yield(PlayerLoopTiming.FixedUpdate);
        
        // ==================================================
        // 2 + 3. RESTORE ROPES SEQUENTIALLY
        // ==================================================
        await RestoreRopesSequentialAsync();
        
        // ==================================================
        // 4. RESUME SOLVER
        // ==================================================
        
        
        solver.enabled = true;
        
        await UniTask.Delay(3000);
        
        // for (int i = 0; i < ropeControllers.Length; i++)
        // {
        //     ropeControllers[i].Resume();
        // }

        Debug.Log("[MAP] Restore completed");
    }
    
    private async UniTask RestoreRopesSequentialAsync()
    {
        for (int r = 0; r < cachedState.ropes.Length; r++)
        {
            var ropeState = cachedState.ropes[r];
            var rope = ropeState.rope;
            var solverInstance = rope.solver;
            var indices = rope.solverIndices;

            // --- 1. Restore rope length ---
            var cursor = rope.GetComponent<ObiRopeCursor>();
            float delta = ropeState.restLength - rope.restLength;
            cursor.ChangeLength(delta);

            // cho solver update topology
            await UniTask.Yield(PlayerLoopTiming.FixedUpdate);

            // --- 2. Restore rope shape (multiple steps) ---
            for (int step = 0; step < restoreSteps; step++)
            {
                int count = Mathf.Min(
                    rope.activeParticleCount,
                    ropeState.particleWorldPositions.Length
                );

                for (int i = 0; i < count; i++)
                {
                    int solverIndex = indices[i];

                    Vector3 targetLocal =
                        solverInstance.transform.InverseTransformPoint(
                            ropeState.particleWorldPositions[i]
                        );

                    solverInstance.positions[solverIndex] = Vector3.Lerp(
                        solverInstance.positions[solverIndex],
                        targetLocal,
                        restoreStrength
                    );
                }

                await UniTask.Yield(PlayerLoopTiming.FixedUpdate);
            }

            // --- 3. Cho solver "chốt" rope này ---
            await UniTask.Yield(PlayerLoopTiming.FixedUpdate);
            await UniTask.Yield(PlayerLoopTiming.FixedUpdate);
        }
    }

}
