using System.ComponentModel.DataAnnotations;
namespace HumanBattleServer.Entities;

//이 모델은 데이터 베이스의 테이블과  1:1로 연결된다.
public class User 
{
    //기본키 (PK) 자동증가. DB 내부 식별용
    public int Id { get; set; }
    
    //로그인 계정 아이디, 고유(unique)해야함
    [Required] [MaxLength(50)]
    public string Username { get; set; } = null!; //!을 붙어 실행 시점에는 null아니게 될 것이니 널에이블 경고를 띄우지말라. 라고 알린다. (관용 연산자라 불림)

    //화면에 표시되는 이름(닉네임)
    [Required] [MaxLength(50)]
    public string Nickname { get; set; } = null!;

    // 해시된 비밀번호, 원문은 절대 저장하지 않는다.
    [Required]
    public string PasswordHash { get; set; } = null!;
    
    //보유 자원
    public long Gold { get; set; }
    public long Gems { get; set; }
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow; //계정 생성 시작(UTC)
    
    //계정 세팅 관련
    public ICollection<UserUnit> Units { get; set; } = new List<UserUnit>(); //보유한 유닛 목록
    public GuildMember? GuildMembership { get; set; }
    // 같은 계정의 동시 가입/신청 처리를 감지하는 EF Core 동시성 토큰.
    public Guid GuildRevision { get; set; } = Guid.NewGuid();
    public Guid DeckRevision { get; set; } = Guid.NewGuid();
    

}
