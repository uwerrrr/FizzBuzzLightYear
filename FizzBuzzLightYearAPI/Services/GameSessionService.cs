using FizzBuzzLightYearAPI.Context;
using FizzBuzzLightYearAPI.DTOs;
using FizzBuzzLightYearAPI.DTOs.GameSession;
using FizzBuzzLightYearAPI.DTOs.Question;
using FizzBuzzLightYearAPI.Models;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace FizzBuzzLightYearAPI.Services;

public class GameSessionService
{
    private readonly APIDbContext _context;
    private readonly GameService _gameService;
    private readonly QuestionService _questionService;

    public GameSessionService(APIDbContext context, GameService gameService, QuestionService questionService)
    {
        _context = context;
        _gameService = gameService;
        _questionService = questionService;
    }


    public async Task<GameSessionResponseDTO> StartNewSessionAsync(StartGameSessionDTO request)
    {
        var game = await _gameService.GetAGameWithRulesByIdAsync(request.GameId);
        
        var newGameSession = new GameSession
        {
            GameId = game.GameId,
            Game = game,
            StartTime = DateTime.UtcNow,
            DurationSeconds = request.DurationSeconds,
            EndTime = DateTime.UtcNow.AddSeconds(request.DurationSeconds),
            IsActive = true,
            Player = request.PlayerName
        };

        _context.GameSessions.Add(newGameSession);
        await _context.SaveChangesAsync();

        // Generate first question
        var firstQuestion = await _questionService.GenerateQuestionAsync(newGameSession);

        // TODO: mapper here
        return new GameSessionResponseDTO
        {
            SessionId = newGameSession.SessionId,
            Rules = game.Rules.Select(r => new RuleDTO 
            {
                DivisibleBy = r.DivisibleBy,
                ReplaceWith = r.ReplaceWith
            }).ToList(),
            StartTime = newGameSession.StartTime,
            EndTime = newGameSession.EndTime,
            IsActive = true,
            CurrentQuestion = new QuestionDTO
            {
                QuestionId = firstQuestion.QuestionId,
                Number = firstQuestion.Number
            }
        };
    }
    
    
    public async Task<AnswerResponseDTO> ProcessAnswerAsync(SubmitAnswerDTO submittedAnswer)
    {
        // get session data from db
        var session = await _context.GameSessions
            .Include(s => s.Game)
            .ThenInclude(g => g.Rules)
            .Include(s => s.Questions)
            .FirstOrDefaultAsync(s => s.SessionId == submittedAnswer.SessionId);

        if (session == null)
            throw new Exception("Session not found");

        var question = session.Questions.FirstOrDefault(q => q.QuestionId == submittedAnswer.QuestionId);


        if (question == null)
            throw new Exception("Question not found");
        

        // Update question with user's submittedAnswer
        question.PlayerAnswer = submittedAnswer.PlayerAnswer;
        
        // check if player answer correct
        question.IsCorrect = string.Equals(
            submittedAnswer.PlayerAnswer.Trim(), 
            question.ExpectedAnswer.Trim(), 
            StringComparison.OrdinalIgnoreCase);

        if (question.IsCorrect == true)
            session.CorrectAnswerNum++;
        else
            session.IncorrectAnswerNum++;

        // Generate next question if game is still active
        Question? nextQuestion = null;
        if (DateTime.UtcNow < session.EndTime)
        {
            nextQuestion = await _questionService.GenerateQuestionAsync(session);
        }
        else
        {
            session.IsActive = false;
        }

        // if (!session.IsActive || DateTime.UtcNow > session.EndTime)
        // {
        //     session.IsActive = false;
        //     await _context.SaveChangesAsync();
        //     return new AnswerResponseDTO
        //     {
        //         GameEnded = true
        //     };
        // }
        
        await _context.SaveChangesAsync();

        return new AnswerResponseDTO
        {
            IsCorrect = question.IsCorrect ?? false,
            CorrectAnswer = question.ExpectedAnswer,
            PlayerAnswer = submittedAnswer.PlayerAnswer,
            NextQuestion = nextQuestion != null ? new QuestionDTO
            {
                QuestionId = nextQuestion.QuestionId,
                Number = nextQuestion.Number
            } : null,
            GameEnded = !session.IsActive,
        };
    }
    
    
    public async Task<GameSessionStatsDTO> GetSessionStatsAsync(Guid sessionId)
    {
        var session = await GetGameSessionById(sessionId);

        // TODO: mapping
        return new GameSessionStatsDTO
        {
            CorrectAnswerNum = session.CorrectAnswerNum,
            IncorrectAnswerNum = session.IncorrectAnswerNum
        };
    }
    
    ///////// private methods
    
    private async Task<GameSession> GetGameSessionById(Guid sessionId)
    {
        // TODO: put this in repo
        var session = await _context.GameSessions
            .FirstOrDefaultAsync(s => s.SessionId == sessionId);

        if (session == null)
            throw new Exception("Session not found");
        return session;
    }

}