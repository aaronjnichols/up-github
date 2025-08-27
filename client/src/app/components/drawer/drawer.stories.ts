import type { Meta, StoryObj } from '@storybook/angular';

import { Drawer } from './drawer';

const meta: Meta<Drawer> = {
  title: 'Unified Platform/Drawer',
  component: Drawer,
};

export default meta;

type Story = StoryObj<Drawer>;

export const Open: Story = {
  args: {
    isOpen: true,
  },
};

export const Closed: Story = {};
