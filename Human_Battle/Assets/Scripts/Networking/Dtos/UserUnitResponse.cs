namespace Networking.Dtos
{
    public class UserUnitResponse
    {
        public int Id { get; set; }
        public int UnitDefinitionId { get; set; }
        public string Name { get; set; }
        public int Level { get; set; }
        public int CardCount { get; set; }
    }
}
