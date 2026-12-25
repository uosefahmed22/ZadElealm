using AdminDashboard.Commands.CourseQuizCommand;
using AdminDashboard.Mappers;
using AdminDashboard.Models;
using AdminDashboard.Services.QuizWriting;
using MediatR;
using ZadElealm.Core.Errors;
using ZadElealm.Core.Localization;
using ZadElealm.Core.Models;
using ZadElealm.Core.Repositories;
using ZadElealm.Core.Specifications.Quiz;

namespace AdminDashboard.Handlers.CourseQuizHandler;

public sealed class WriteCourseQuizQuestionsCommandHandler : IRequestHandler<WriteCourseQuizQuestionsCommand, ApiResponse>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IQuizWriter _quizWriter;

    public WriteCourseQuizQuestionsCommandHandler(IUnitOfWork unitOfWork, IQuizWriter quizWriter)
    {
        _unitOfWork = unitOfWork;
        _quizWriter = quizWriter;
    }

    public async Task<ApiResponse> Handle(WriteCourseQuizQuestionsCommand request, CancellationToken cancellationToken)
    {
        var draft = await _unitOfWork.Repository<CourseQuizDraft>()
            .GetEntityWithSpecAsync(new CourseQuizDraftSpecification(request.CourseId), cancellationToken);
        if (draft == null)
            return new ApiResponse(404);
        if (draft.Topic.Length == 0)
            return new ApiResponse(400, "اكتب موضوع الاختبار أولًا، أو اضغط «اقترح الموضوع».");

        // An empty card is a place to fill, not a question to keep.
        var questions = draft.ReadQuestions().Where(question => !string.IsNullOrWhiteSpace(question.Text)).ToList();
        var missing = CourseQuizRules.QuestionsPerQuiz - questions.Count;
        if (missing <= 0)
            return new ApiResponse(400, "الاختبار مكتمل. احذف سؤالًا ليُكتب غيره.");

        try
        {
            var written = await _quizWriter.WriteQuestionsAsync(
                draft.Topic,
                missing,
                questions.Select(question => question.Text!).ToList(),
                cancellationToken);

            draft.Write(draft.Topic, [.. questions, .. written]);
            await _unitOfWork.Complete(cancellationToken);

            return new ApiResponse(200, written.Count < missing
                ? $"أُضيفت {ArabicNumerals.Format(written.Count)} من الأسئلة، وبقي {ArabicNumerals.Format(missing - written.Count)}. اضغط الزر مرة أخرى لإكمالها."
                : "كُتبت الأسئلة وحُفظت مسودة لا يراها الطلاب. راجعها ثم انشرها.");
        }
        catch (QuizWriterException exception)
        {
            return new ApiResponse(502, exception.Message);
        }
    }
}
