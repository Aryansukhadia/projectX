namespace ProjectX.EditorTools.Content
{
    /// <summary>Text used by the world components: checkpoints and collectibles.</summary>
    public static class WorldContent
    {
        public static void Fill(ContentBuilder b)
        {
            b.Text("toast.checkpoint", "Checkpoint reached. Health restored.");
            // {0} is how many of that kind the player has found so far.
            b.Text("toast.echo", "Womb memory {0} of 3 recovered. Insight grows.");
            b.Text("toast.banner", "Fallen banner raised ({0}). Honour gained.");
            b.Text("toast.lore", "An echo in the dust. Honour gained.");
        }
    }
}
