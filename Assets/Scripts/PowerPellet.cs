using UnityEngine;

// Power pellet: bolinha grande dos cantos. Comê-la ativa o PowerMode
// (fantasmas assustados e comíveis). Pulsa para chamar atenção.
public class PowerPellet : Collectible
{
    public override int PointValue => 50;

    Vector3 baseScale;
    float pulseTime;

    void Start()
    {
        // Em Start (não Awake): o builder define a escala final depois de anexar o componente.
        baseScale = transform.localScale;
    }

    void Update()
    {
        pulseTime += Time.deltaTime;
        float pulse = 1f + 0.18f * Mathf.Sin(pulseTime * 5f);
        transform.localScale = baseScale * pulse;
    }
}
