import {themes as prismThemes} from 'prism-react-renderer';
import type {Config} from '@docusaurus/types';
import type * as Preset from '@docusaurus/preset-classic';

// This runs in Node.js - Don't use client-side code here (browser APIs, JSX...)

// QuestXLib version shown in the vendordep URL. QuestX has not published a release yet, and the
// maven.questx.gg host in that URL does not exist; update both when a release is published.
const questxLibVersion = '2026-2.2.0';

const config: Config = {
  title: 'QuestX',
  tagline: 'The next generation navigation solution',
  favicon: 'img/branding/QuestXLogoSquare.svg',

  // Set the production url of your site here
  url: 'https://questx.gg',
  // Set the /<baseUrl>/ pathname under which your site is served
  // For GitHub pages deployment, it is often '/<projectName>/'
  baseUrl: '/',

  organizationName: 'AadiJo',
  projectName: 'questx',

  onBrokenLinks: 'throw',

  markdown: {
    hooks: {
      onBrokenMarkdownLinks: 'warn',
    },
  },

  // Even if you don't use internationalization, you can use this field to set
  // useful metadata like html lang. For example, if your site is Chinese, you
  // may want to replace "en" with "zh-Hans".
  i18n: {
    defaultLocale: 'en',
    locales: ['en'],
  },

  customFields: {
    buildTime: new Date().toLocaleDateString('en-US', {
      year: 'numeric',
      month: 'short',
      day: 'numeric'
    }),
    questxLibVersion,
  },

  plugins: [
    require('./plugins/awards-csv-loader'),
    [
      require('./plugins/github-releases-loader'),
      {
        repository: 'AadiJo/questx',
        monthsToCheck: 3,
        defaultCount: 1250 // Fallback if GitHub API fails
      }
    ]
  ],

  presets: [
    [
      'classic',
      {
        docs: {
          sidebarPath: './sidebars.ts',
          editUrl: 'https://github.com/AadiJo/questx/tree/main/docs/',
        },
        blog: false,
        theme: {
          customCss: './src/css/custom.css',
        },
      } satisfies Preset.Options,
    ],
  ],

  themeConfig: {
    navbar: {
      title: '',
      logo: {
        alt: 'Logo',
        src: 'img/branding/QuestXLogo.svg',
        srcDark: 'img/branding/QuestXLogo-Dark.svg',
      },
      items: [
        {
          type: 'docSidebar',
          sidebarId: 'docsSidebar',
          position: 'left',
          label: 'Docs',
        },
        {
          type: 'dropdown',
          label: 'API Reference',
          position: 'left',
          items: [
            {
              label: 'NetworkTables',
              to: '/docs/api-reference/networktables',
            },
            {
              label: 'Web API',
              to: '/docs/api-reference/web-api',
            },
            {
              label: 'Protocol Buffers (source)',
              href: 'https://github.com/AadiJo/questx/tree/main/protos',
            },
            {
              label: 'Java library (source)',
              href: 'https://github.com/AadiJo/questx/tree/main/questx-lib',
            },
          ],
        },
        {
          href: 'https://github.com/AadiJo/questx',
          label: 'GitHub',
          position: 'right',
        },
      ],
    },
    footer: {
      style: 'dark',
      links: [
        {
          title: 'Docs',
          items: [
            {
              label: 'Getting Started',
              to: '/docs/getting-started/about',
            },
            {
              label: 'Development Guide',
              to: '/docs/development/development-setup',
            },
          ],
        },
        {
          title: 'API Reference',
          items: [
            {
              label: 'NetworkTables',
              to: '/docs/api-reference/networktables',
            },
            {
              label: 'Web API',
              to: '/docs/api-reference/web-api',
            },
            {
              label: 'Protocol Buffers (source)',
              href: 'https://github.com/AadiJo/questx/tree/main/protos',
            },
          ],
        },
        {
          title: 'Community',
          items: [
            {
              label: 'QuestNav Discord',
              href: 'https://discord.gg/Zfan2qgkRZ',
            },
          ],
        },
        {
          title: 'Need Help?',
          items: [
            {
              label: 'Report Issues',
              href: 'https://github.com/AadiJo/questx/issues',
            },
            {
              label: 'Contributing Guide',
              to: '/docs/development/contributing',
            },
          ],
        },
        {
          title: 'More',
          items: [
            {
              label: 'QuestX on GitHub',
              href: 'https://github.com/AadiJo/questx',
            },
            {
              label: 'QuestNav (upstream)',
              href: 'https://github.com/QuestNav/QuestNav',
            },
          ],
        },
      ],
      copyright: 'QuestX is a fork of QuestNav. Licensed under the MIT License.',
    },
    prism: {
      theme: prismThemes.vsLight,
      darkTheme: prismThemes.vsDark,
      additionalLanguages: ['java']
    },
  } satisfies Preset.ThemeConfig,
};

export default config;
