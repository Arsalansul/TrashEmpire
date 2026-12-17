namespace TrashEmpire
{
    public sealed class ProductionLine
    {
        public ProductionRecipe Recipe { get; }
        public int Input { get; private set; }
        public int Output { get; private set; }
        public float Remaining { get; private set; }
        public bool Running => Remaining > 0;
        public int Capacity => Recipe.storageBatches * Recipe.outputCount;
        public bool CanLoad => !Running && Output + Recipe.outputCount <= Capacity;

        public ProductionLine(ProductionRecipe recipe)
        {
            Recipe = recipe;
        }

        internal bool Load()
        {
            if (!CanLoad) return false;
            if (++Input == Recipe.inputCount) Remaining = Recipe.seconds;
            return true;
        }

        internal bool Advance(float dt)
        {
            if (!Running || dt <= 0) return false;
            Remaining = System.Math.Max(0, Remaining - dt);
            if (Running) return false;
            Input = 0;
            Output += Recipe.outputCount;
            return true;
        }

        internal bool Take()
        {
            if (Output == 0) return false;
            Output--;
            return true;
        }
    }
}
