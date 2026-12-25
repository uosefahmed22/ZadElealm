using ZadElealm.Core.Errors;
using ZadElealm.Core.Models;
using ZadElealm.Core.ServiceDto;

namespace ZadElealm.Service.Quizzes;

internal static class QuizGrader
{
    private const int PassingScore = 60;

    public static ApiDataResponse? ValidateSubmission(string userId, QuizSubmissionDto submission)
    {
        if (string.IsNullOrWhiteSpace(userId) || submission == null || submission.QuizId <= 0)
            return new ApiDataResponse(400, null, "بيانات تسليم الاختبار غير صالحة");

        submission.StudentAnswers ??= new List<StudentAnswerDto>();

        if (submission.StudentAnswers.Any(answer =>
                answer == null || answer.QuestionId <= 0 || answer.ChoiceId <= 0))
            return new ApiDataResponse(400, null, "بيانات الإجابات غير صالحة");

        var duplicateQuestions = submission.StudentAnswers
            .GroupBy(answer => answer.QuestionId)
            .Where(group => group.Count() > 1)
            .Select(group => group.Key)
            .ToList();

        return duplicateQuestions.Count > 0
            ? new ApiDataResponse(400, null,
                $"تم تقديم إجابتين أو أكثر لنفس السؤال: {string.Join(", ", duplicateQuestions)}")
            : null;
    }

    public static ApiDataResponse? ValidateAnswers(
        Quiz? quiz,
        IReadOnlyCollection<StudentAnswerDto> answers)
    {
        if (quiz == null)
            return new ApiDataResponse(404, null, "الاختبار غير موجود");

        if (quiz.Questions == null || quiz.Questions.Count == 0)
            return new ApiDataResponse(400, null, "الاختبار لا يحتوي على أسئلة");

        var questionsById = quiz.Questions.ToDictionary(question => question.Id);
        foreach (var answer in answers)
        {
            if (!questionsById.TryGetValue(answer.QuestionId, out var question))
                return new ApiDataResponse(400, null, $"السؤال غير موجود: {answer.QuestionId}");

            if (question.Choices == null || question.Choices.All(choice => choice.Id != answer.ChoiceId))
                return new ApiDataResponse(400, null, $"الخيار غير صالح للسؤال: {answer.QuestionId}");
        }

        return null;
    }

    public static QuizGrade Grade(
        Quiz quiz,
        IReadOnlyCollection<StudentAnswerDto> answers)
    {
        var answerMap = answers.ToDictionary(answer => answer.QuestionId);
        var questionResults = new List<QuestionResultDto>(quiz.Questions.Count);
        var correctAnswers = 0;

        foreach (var question in quiz.Questions)
        {
            var hasAnswer = answerMap.TryGetValue(question.Id, out var answer);
            var isCorrect = hasAnswer && question.CorrectChoiceId == answer!.ChoiceId;
            if (isCorrect)
                correctAnswers++;

            questionResults.Add(new QuestionResultDto
            {
                QuestionId = question.Id,
                QuestionText = question.Text,
                IsCorrect = isCorrect,
                SelectedChoice = hasAnswer ? answer!.ChoiceId : 0,
                CorrectChoice = question.CorrectChoiceId
            });
        }

        var totalQuestions = quiz.Questions.Count;
        var score = (correctAnswers * 100) / totalQuestions;
        if (score < PassingScore)
            questionResults.ForEach(result => result.CorrectChoice = null);

        return new QuizGrade(
            score,
            score >= PassingScore,
            totalQuestions,
            correctAnswers,
            totalQuestions - answerMap.Count,
            questionResults);
    }
}

internal sealed record QuizGrade(
    int Score,
    bool IsCompleted,
    int TotalQuestions,
    int CorrectAnswers,
    int UnansweredQuestions,
    List<QuestionResultDto> QuestionResults);
