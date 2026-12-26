namespace Networking.Dtos
{
    public class CreateGuildRequest
    {
        public string Name { get; set; }
        public int JoinMode { get; set; } = 1;
    }
}
