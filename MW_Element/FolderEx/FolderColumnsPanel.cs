using System;
using System.Windows;
using System.Windows.Controls;

namespace WindowsCostumizeWizard.MW_Element.FolderEx
{
    public class FolderColumnsPanel : Panel
    {
        protected override Size MeasureOverride(Size availableSize)
        {
            // Висота, яку реально має ListView.
            // Якщо WPF дав Infinity — використовуємо висоту viewport
            // через ActualHeight батьківського елемента.
            double maxHeight = availableSize.Height;

            if (double.IsInfinity(maxHeight) || maxHeight <= 0)
            {
                maxHeight = 0;

                if (VisualParent is FrameworkElement parent &&
                    parent.ActualHeight > 0)
                {
                    maxHeight = parent.ActualHeight;
                }

                if (maxHeight <= 0)
                    maxHeight = 400;
            }

            double columnWidth = 0;
            double columnHeight = 0;
            double totalWidth = 0;

            foreach (UIElement child in InternalChildren)
            {
                // Ширина вільна, але висота обмежена висотою колонки.
                child.Measure(new Size(double.PositiveInfinity, maxHeight));

                Size size = child.DesiredSize;

                // Переходимо до наступної колонки.
                if (columnHeight > 0 && columnHeight + size.Height > maxHeight)
                {
                    totalWidth += columnWidth;
                    columnWidth = 0;
                    columnHeight = 0;
                }

                columnWidth = Math.Max(columnWidth, size.Width);
                columnHeight += size.Height;
            }

            if (InternalChildren.Count > 0)
                totalWidth += columnWidth;

            return new Size(totalWidth, maxHeight);
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            double maxHeight = finalSize.Height;
            if (double.IsInfinity(maxHeight) || maxHeight <= 0)
                maxHeight = 400;

            double x = 0;
            double y = 0;
            double columnWidth = 0;
            int columnStart = 0;

            for (int i = 0; i < InternalChildren.Count; i++)
            {
                UIElement child = InternalChildren[i];
                Size size = child.DesiredSize;

                // Наступна колонка.
                if (y > 0 && y + size.Height > maxHeight)
                {
                    ArrangeColumn(columnStart, i, x, columnWidth);
                    x += columnWidth;
                    y = 0;
                    columnWidth = 0;
                    columnStart = i;
                }

                y += size.Height;
                columnWidth = Math.Max(columnWidth, size.Width);
            }

            // Остання колонка.
            if (columnStart < InternalChildren.Count)
            {
                ArrangeColumn(columnStart, InternalChildren.Count, x, columnWidth);
                x += columnWidth;
            }

            return new Size(Math.Max(x, finalSize.Width), finalSize.Height);
        }

        private void ArrangeColumn(int start, int end, double x, double width)
        {
            double y = 0;
            for (int i = start; i < end; i++)
            {
                UIElement child = InternalChildren[i];
                double height = child.DesiredSize.Height;
                child.Arrange(new Rect(x, y, width, height));
                y += height;
            }
        }
    }
}