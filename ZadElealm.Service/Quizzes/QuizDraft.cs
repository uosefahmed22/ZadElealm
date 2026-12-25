using ZadElealm.Core.Errors;
using ZadElealm.Core.Models;
using ZadElealm.Core.ServiceDto;

namespace ZadElealm.Service.Quizzes;

// Turns the quiz an administrator submits into a quiz that can be stored.
internal static class QuizDraft
{
    public static ApiResponse? Validate(CreateQuizDto quizDto)
    {
        if (quizDto == null)
            return new ApiResponse(400, "بيانات الاختبار مطلوبة");

        if (quizDto.CourseId <= 0 || string.IsNullOrWhiteSpace(quizDto.Name) ||
            string.IsNullOrWhiteSpace(quizDto.Description) ||
            quizDto.Questions == null || quizDto.Questions.Count == 0)
            return new ApiResponse(400, "بيانات الاختبار غير مكتملة");

        foreach (var question in quizDto.Questions)
        {
            var questionError = ValidateQuestion(question);
            if (questionError != null)
                return questionError;
        }

        return null;
    }

    public static Quiz Build(CreateQuizDto quizDto)
        => new()
        {
            Name = quizDto.Name,
            Description = quizDto.Description,
            CourseId = quizDto.CourseId,
            Questions = quizDto.Questions.Select(questionDto => new Question
            {
                Text = questionDto.Text,
                Choices = questionDto.Choices.Select(choiceDto => new Choice
                {
                    Text = choiceDto.Text
                }).ToList()
            }).ToList()
        };

    // Choice ids exist only after the quiz is first saved.
    public static void SetCorrectChoices(Quiz quiz, IReadOnlyList<CreateQuestionDto> questions)
    {
        for (var index = 0; index < questions.Count; index++)
        {
            var correctChoiceIndex = questions[index].CorrectChoiceIndex;
            quiz.Questions[index].CorrectChoiceId = quiz.Questions[index].Choices[correctChoiceIndex].Id;
        }
    }

    private static ApiResponse? ValidateQuestion(CreateQuestionDto question)
    {
        if (question == null || string.IsNullOrWhiteSpace(question.Text) ||
            question.Choices == null || question.Choices.Count < 2)
            return new ApiResponse(400, "يجب أن يحتوي كل سؤال على خيارين على الأقل");

        if (question.CorrectChoiceIndex < 0 || question.CorrectChoiceIndex >= question.Choices.Count)
            return new ApiResponse(400, "الإجابة الصحيحة غير موجودة في الخيارات");

        return question.Choices.Any(choice => choice == null || string.IsNullOrWhiteSpace(choice.Text))
            ? new ApiResponse(400, "نصوص الخيارات مطلوبة")
            : null;
    }
}
