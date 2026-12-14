<?php

/**
 * Critiq Solutions theme for Matomo.
 *
 * Colors mirror /branding/tokens.css in the critiq-solutions repository.
 * Each value is [light mode, dark mode].
 *
 * @license https://www.gnu.org/licenses/gpl-3.0.html GPL v3 or later
 */

namespace Piwik\Plugins\CritiqTheme;

use Piwik\Plugin;

class CritiqTheme extends Plugin
{
    public function registerEvents()
    {
        return [
            'Theme.configureThemeVariables' => 'configureThemeVariables',
        ];
    }

    public function configureThemeVariables(Plugin\ThemeStyles $vars): void
    {
        $navy = '#14213D';
        $navy700 = '#1E2F55';
        $amber = '#FCA311';
        $chart = '#2B59C3';

        $vars->fontFamilyBase = '"Segoe UI", -apple-system, BlinkMacSystemFont, Roboto, "Helvetica Neue", Arial, sans-serif';
        $vars->colorBrand = [$navy, $amber];
        $vars->colorBrandContrast = ['#ffffff', $navy];
        $vars->colorLink = [$chart, '#8FB0FF'];
        $vars->colorTextBrand = [$navy, $amber];
        $vars->colorBaseSeries = $chart;
        $vars->colorFocusRing = $amber;

        $vars->colorBackgroundBase = ['#F3F4F6', '#0E1729'];
        $vars->colorBackgroundContrast = ['#ffffff', '#16223B'];
        $vars->colorBackgroundBrandTinyContrast = ['#FFF8EB', '#1A2740'];
        $vars->colorBackgroundBrandLowContrast = ['#FFEFD0', '#1E2F55'];
        $vars->colorBorderBrand = ['#FDD58A', '#3A4A6E'];

        $vars->colorHeaderBackground = [$navy, '#0B1424'];
        $vars->colorHeaderText = ['#ffffff', '#E5E7EB'];

        $vars->colorMenuContrastBackground = ['#ffffff', '#16223B'];
        $vars->colorMenuContrastText = [$navy, '#CBD5E1'];
        $vars->colorMenuContrastTextSelected = [$navy, '#ffffff'];
        $vars->colorMenuContrastTextActive = [$chart, $amber];
        $vars->colorMenuContrastBackgroundHover = ['#F3F4F6', $navy700];

        $vars->colorWidgetTitleBackground = ['#ffffff', '#16223B'];
        $vars->colorWidgetTitleText = [$navy, '#E5E7EB'];
    }
}
