using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;

namespace Application.Features.EngineeringSupervision.Evaluations
{
    /// <summary>حساب بطاقة تقييم المقاول: خمس علامات لكل بند، ثم النسبة والتصنيف كما في بطاقتهم</summary>
    public static class SupervisionEvaluationRules
    {
        public const int MaxScore = 5;

        public static decimal Percent(int total, int criteria) =>
            criteria == 0 ? 0 : Math.Round(total * 100m / (criteria * MaxScore), 2, MidpointRounding.AwayFromZero);

        public static SupervisionEvaluationGrade Grade(decimal percent) => percent switch
        {
            >= 90 => SupervisionEvaluationGrade.Excellent,
            >= 80 => SupervisionEvaluationGrade.VeryGood,
            >= 70 => SupervisionEvaluationGrade.Good,
            >= 60 => SupervisionEvaluationGrade.Acceptable,
            _ => SupervisionEvaluationGrade.Weak
        };

        /// <summary>العلامات كاملة من النموذج: يعدّل الموجود ويضيف الجديد ويحذف ما غاب</summary>
        public static void Write(SupervisionEvaluation evaluation, IReadOnlyCollection<SupervisionEvaluationScoreFormDto> scores, IReadOnlySet<int> criteria)
        {
            var saved = evaluation.Scores.ToDictionary(s => s.CriterionId);
            var written = new HashSet<int>();
            foreach (var dto in scores)
            {
                if (!written.Add(dto.CriterionId)) throw new InvalidOperationException("بند مكرر في التقييم — لكل بند علامة واحدة");
                if (saved.TryGetValue(dto.CriterionId, out var score)) score.Score = dto.Score;
                else if (criteria.Contains(dto.CriterionId))
                    evaluation.Scores.Add(new SupervisionEvaluationScore { CriterionId = dto.CriterionId, Score = dto.Score });
                else throw new KeyNotFoundException("بند غير موجود في بطاقة التقييم — أعد تحميل الصفحة");
            }
            evaluation.Scores.RemoveAll(s => !written.Contains(s.CriterionId));
        }

        public static List<SupervisionEvaluationAxisDto> Axes(IEnumerable<SupervisionCriterionRow> criteria) =>
            criteria.GroupBy(c => (c.AxisNumber, c.AxisTitle)).OrderBy(g => g.Key.AxisNumber)
                .Select(g => new SupervisionEvaluationAxisDto
                {
                    Number = g.Key.AxisNumber,
                    Title = g.Key.AxisTitle,
                    Total = g.Sum(c => c.Score ?? 0),
                    MaxTotal = g.Count() * MaxScore,
                    Criteria = g.Select(c => new SupervisionEvaluationCriterionDto { Id = c.Id, Text = c.Text, Score = c.Score }).ToList()
                })
                .ToList();

        /// <summary>تقييم مقاول من بطاقاته المؤرشفة (مرتبة من الأقدم)</summary>
        public static SupervisionContractorRatingDto? Rating(IReadOnlyList<SupervisionRatingRow> evaluations)
        {
            if (evaluations.Count == 0) return null;
            var average = Math.Round(evaluations.Average(e => Percent(e.Total, e.Criteria)), 2, MidpointRounding.AwayFromZero);
            var last = evaluations[^1];
            var lastPercent = Percent(last.Total, last.Criteria);
            return new SupervisionContractorRatingDto
            {
                Count = evaluations.Count,
                AveragePercent = average,
                AverageGrade = (int)Grade(average),
                AverageGradeName = SupervisionRules.Name(Grade(average)),
                LastDate = last.Date,
                LastPercent = lastPercent,
                LastGrade = (int)Grade(lastPercent),
                LastGradeName = SupervisionRules.Name(Grade(lastPercent)),
                LastRecommendation = (int)last.Recommendation,
                LastRecommendationName = SupervisionRules.Name(last.Recommendation)
            };
        }
    }
}
