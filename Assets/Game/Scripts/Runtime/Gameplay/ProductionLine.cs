namespace TrashEmpire
{
    public sealed class ProductionLine
    {
        public ProductionRecipe Recipe { get; }
        public int Input { get; private set; }
        public int Output { get; private set; }
        public float Progress => elapsed / Recipe.secondsPerItem;
        public bool Running => Input > 0 && Output < Capacity;
        public int Capacity => Recipe.outputCapacity;
        public bool CanLoad => Input < Recipe.inputCapacity && Output < Capacity;
        float elapsed;

        public ProductionLine(ProductionRecipe recipe)
        {
            Recipe = recipe;
        }

        internal void Restore(int input, int output, float progress)
        {
            Input = input;
            Output = output;
            elapsed = progress * Recipe.secondsPerItem;
        }

        internal bool Load()
        {
            if (!CanLoad) return false;
            Input++;
            return true;
        }

        internal bool Advance(float dt)
        {
            if (!Running || dt <= 0) return false;
            elapsed += dt;
            int before = Output;
            while (Running && elapsed >= Recipe.secondsPerItem * .999999f)
            {
                elapsed = System.Math.Max(0, elapsed - Recipe.secondsPerItem);
                Input--;
                Output++;
            }
            if (!Running) elapsed = 0;
            return before != Output;
        }

        internal bool Take()
        {
            if (Output == 0) return false;
            Output--;
            return true;
        }
    }
}
