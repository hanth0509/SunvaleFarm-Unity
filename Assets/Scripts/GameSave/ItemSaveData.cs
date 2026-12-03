namespace GameSave
{
    [System.Serializable]
    public struct ItemSaveData
    {
        public int id;
        public int quantity;

        public ItemSaveData(int id, int quantity)
        {
            this.id = id;
            this.quantity = quantity;
        }
    }
}
