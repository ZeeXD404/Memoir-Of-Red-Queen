using UnityEngine;

namespace RedQueen.Characters
{
    public sealed class SintyaFacialExpressionDriver : MonoBehaviour
    {
        [SerializeField] private SkinnedMeshRenderer faceMesh;
        [SerializeField] private int smileBlendshapeIndex = -1;
        [SerializeField] private int jawOpenBlendshapeIndex = -1;
        [SerializeField] private int browFurrowBlendshapeIndex = -1;
        [SerializeField] private Transform fallbackJawBone;

        private float _laughPhase;
        private float _currentSmile;
        private float _currentJaw;

        private void Awake()
        {
            if (faceMesh == null)
            {
                faceMesh = GetComponentInChildren<SkinnedMeshRenderer>();
            }
        }

        public void UpdateExpression(bool isLaughing, float hostility, float deltaTime)
        {
            float targetSmile = isLaughing ? 85f : Mathf.Lerp(0f, 35f, hostility);
            float targetJaw = 0f;

            if (isLaughing)
            {
                _laughPhase += deltaTime * 15f;
                targetJaw = 30f + Mathf.Abs(Mathf.Sin(_laughPhase)) * 55f;
            }
            else if (hostility > 0.65f)
            {
                targetJaw = 22f;
            }

            _currentSmile = Mathf.MoveTowards(_currentSmile, targetSmile, deltaTime * 220f);
            _currentJaw = Mathf.MoveTowards(_currentJaw, targetJaw, deltaTime * 260f);

            if (faceMesh != null && faceMesh.sharedMesh != null)
            {
                int count = faceMesh.sharedMesh.blendShapeCount;
                if (smileBlendshapeIndex >= 0 && smileBlendshapeIndex < count)
                    faceMesh.SetBlendShapeWeight(smileBlendshapeIndex, _currentSmile);
                if (jawOpenBlendshapeIndex >= 0 && jawOpenBlendshapeIndex < count)
                    faceMesh.SetBlendShapeWeight(jawOpenBlendshapeIndex, _currentJaw);
                if (browFurrowBlendshapeIndex >= 0 && browFurrowBlendshapeIndex < count)
                    faceMesh.SetBlendShapeWeight(browFurrowBlendshapeIndex, hostility * 100f);
            }
            else if (fallbackJawBone != null)
            {
                fallbackJawBone.localRotation = Quaternion.Euler(_currentJaw * 0.25f, 0f, 0f);
            }
        }
    }
}
