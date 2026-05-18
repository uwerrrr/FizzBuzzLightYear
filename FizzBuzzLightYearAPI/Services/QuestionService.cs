using System.Text;
using System.Linq;
using FizzBuzzLightYearAPI.Models;
using FizzBuzzLightYearAPI.Repositories;

namespace FizzBuzzLightYearAPI.Services;

public class QuestionService
{
    private readonly QuestionRepository _questionRepo;
    private readonly Random _random = new Random();
    private const int MIN_NUMBER = 1;
    private const int MAX_NUMBER = 1000;

    public QuestionService(QuestionRepository questionRepo)
    {
        _questionRepo = questionRepo;
    }

    public async Task<Question> GenerateQuestionAsync(GameSession session)
    {
        // get list of used numbers in the game session
        var usedNumbers = await _questionRepo.GetUsedNumbersAsync(session.SessionId);

        // generate random number
        var number = _random.Next(MIN_NUMBER, MAX_NUMBER + 1);

        // Continue generating numbers until a unique one is found
        while (usedNumbers.Contains(number))
        {
            number = _random.Next(MIN_NUMBER, MAX_NUMBER + 1);
        }

        var question = new Question
        {
            SessionId = session.SessionId,
            Number = number,
            ExpectedAnswer = CalculateAnswer(number, session.Game.Rules),
            GeneratedAt = DateTime.UtcNow
        };

        await _questionRepo.AddQuestionAsync(question);

        return question;
    }

    private string CalculateAnswer(int number, List<Rule> rules)
    {
        var result = new StringBuilder();
        var hasMatch = false;

        foreach (var rule in rules.OrderBy(r => r.DivisibleBy))
        {
            if (number % rule.DivisibleBy == 0)
            {
                result.Append(rule.ReplaceWith);
                hasMatch = true;
            }
        }

        return hasMatch ? result.ToString() : number.ToString();
    }
}
