float _DissolveAmount;

half PeaCoverage(float2 local)
{
    if (_DissolveAmount <= 0) return 1;
    float2 cell = floor(local * 86);
    float noise = frac(52.982 * frac(dot(cell, float2(.06711, .00584))));
    return smoothstep(0, .075, noise + .075 - _DissolveAmount);
}
