public interface IMonster
{
    string MonsterID { get; }
    string GetDeathExplanation(int deathCount);
}