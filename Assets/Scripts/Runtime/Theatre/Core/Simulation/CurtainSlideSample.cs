namespace YunaLegend.Theatre.Core
{
    public readonly struct CurtainSlideSample
    {
        public readonly float X;
        public readonly float Y;
        public readonly float TangentX;
        public readonly float TangentY;
        public readonly float Parameter;

        public CurtainSlideSample(float x, float y, float tx, float ty, float parameter)
        {
            X = x;
            Y = y;
            TangentX = tx;
            TangentY = ty;
            Parameter = parameter;
        }
    }
}
